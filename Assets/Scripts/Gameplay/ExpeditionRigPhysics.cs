using UnityEngine;

namespace TerraRush
{
    public class ExpeditionRigPhysics : MonoBehaviour
    {
        public bool isPlayer;
        public string racerName;
        public RigId rigId;
        public PilotId pilotId;
        public BiomeId activeBiome;
        public ComputedRigStats stats;
        public RigVisualHandle visual;
        public BiomeSplineTrack track;

        // Đầu vào điều khiển
        public float inputThrottle;
        public float inputSteer;
        public bool inputHandbrake;
        public bool inputTurbo;

        // Trạng thái vật lý & môi trường
        public Rigidbody Rb { get; private set; }
        public bool Grounded { get; private set; }
        public float ForwardSpeedMs { get; private set; }
        public float SpeedKmh => Mathf.Abs(ForwardSpeedMs) * 3.6f;
        public SurfaceKind CurrentSurface { get; private set; }
        public string SurfaceAlert { get; private set; } = "";

        // Hệ thống Turbo, Nhiệt độ Thân Vỏ & Kỹ Năng Nhân Vật [Q]
        public float TurboEnergy { get; private set; }
        public bool IsTurboFiring { get; private set; }
        public float HullHeat { get; private set; } // 0..100% (tăng trên khe dung nham nếu thiếu giáp)
        public bool Overheated { get; private set; }
        public float SkillActiveTimer { get; private set; }
        public float SkillCooldownTimer { get; private set; }
        public bool IsSkillActive => SkillActiveTimer > 0.01f;
        public bool IsDrifting { get; private set; }

        // Tiến độ vòng đua & Thưởng kỹ thuật
        public int splineIndex;
        public int completedLaps;
        public float totalProgress;
        public bool finishedRace;
        public float finishTime;
        public float currentLapStart;
        public float bestLapTime;
        public int bonusCoinsEarned;
        public int crystalsCollected;
        public float totalDriftMeters;
        public float totalAirtimeSec;

        // Trí tuệ nhân tạo đối thủ
        float aiLaneTarget;
        float aiLaneSwitchTimer;
        float aiSkillPaceMul = 1f;

        AudioSource engineAudio;
        ParticleSystem sprayL, sprayR;
        float boostPadBurstTimer;
        float airborneTimer;
        float stuckTimer;

        static readonly Vector3[] RayOffsets =
        {
            new Vector3(-0.92f, 0.65f,  1.42f),
            new Vector3( 0.92f, 0.65f,  1.42f),
            new Vector3(-0.92f, 0.65f, -1.42f),
            new Vector3( 0.92f, 0.65f, -1.42f)
        };

        public void Initialize(string name, bool player, RigId rig, PilotId pilot, LiveryPreset livery, int[] upgradeLvs, BiomeSplineTrack spline, float aiPace = 1f)
        {
            racerName = name;
            isPlayer = player;
            rigId = rig;
            pilotId = pilot;
            track = spline;
            activeBiome = spline.spec.id;
            aiSkillPaceMul = aiPace;
            stats = TerraCatalog.ComputeStats(rig, pilot, upgradeLvs, activeBiome);
            TurboEnergy = stats.turboCapacity * 0.65f;

            gameObject.layer = 2;
            Rb = gameObject.GetComponent<Rigidbody>();
            if (Rb == null) Rb = gameObject.AddComponent<Rigidbody>();
            Rb.mass = 1350f;
            Rb.linearDamping = 0.08f;
            Rb.angularDamping = 3.8f;
            Rb.centerOfMass = new Vector3(0f, 0.32f, 0.08f);
            Rb.interpolation = RigidbodyInterpolation.Interpolate;
            Rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Rb.constraints = RigidbodyConstraints.None;

            var col = gameObject.GetComponent<BoxCollider>();
            if (col == null) col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.85f, 0f);
            col.size = new Vector3(2.05f, 1.15f, 4.45f);
            var pm = new PhysicsMaterial("RigFrictionless")
            {
                dynamicFriction = 0.04f,
                staticFriction = 0.04f,
                bounciness = 0.08f,
                frictionCombine = PhysicsMaterialCombine.Minimum
            };
            col.sharedMaterial = pm;

            visual = RigAssembler3D.AssembleRig(rig, pilot, livery, upgradeLvs, withSpotlights: player);
            visual.transform.SetParent(transform, false);

            BuildRoosterSprayParticles();

            if (player)
            {
                engineAudio = gameObject.AddComponent<AudioSource>();
                engineAudio.clip = TerraSoundSynth.CreateEngineLoopClip();
                engineAudio.loop = true;
                engineAudio.spatialBlend = 0f;
                engineAudio.volume = 0.25f * ExpeditionProfile.Data.sfxVolume;
                engineAudio.Play();
            }

            aiLaneTarget = Random.Range(-3.6f, 3.6f);
        }

        void BuildRoosterSprayParticles()
        {
            Color sprayCol = Color.white;
            if (activeBiome == BiomeId.ArcticFrost) sprayCol = new Color(0.88f, 0.96f, 1f, 0.65f);
            else if (activeBiome == BiomeId.RainforestJungle) sprayCol = new Color(0.42f, 0.32f, 0.20f, 0.65f);
            else if (activeBiome == BiomeId.VolcanoCaldera) sprayCol = new Color(1.00f, 0.44f, 0.12f, 0.72f);
            else sprayCol = new Color(0.94f, 0.78f, 0.44f, 0.62f);

            sprayL = CreateWheelEmitter(new Vector3(-0.98f, 0.20f, -1.65f), sprayCol);
            sprayR = CreateWheelEmitter(new Vector3(0.98f, 0.20f, -1.65f), sprayCol);
        }

        ParticleSystem CreateWheelEmitter(Vector3 localPos, Color col)
        {
            var go = new GameObject("WheelSpray");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 0.48f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.72f);
            main.startColor = col;
            main.maxParticles = 140;

            var em = ps.emission;
            em.rateOverTime = 0f;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 22f;
            sh.radius = 0.18f;
            go.transform.localRotation = Quaternion.Euler(-155f, 0f, 0f);

            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial =
                TerraShaderBank.ParticleMat(col, activeBiome == BiomeId.VolcanoCaldera);
            return ps;
        }

        public bool TryActivatePilotSkill()
        {
            if (SkillCooldownTimer > 0.01f || SkillActiveTimer > 0.01f) return false;
            var p = TerraCatalog.Pilots[(int)pilotId];
            SkillActiveTimer = p.activeDuration;
            SkillCooldownTimer = p.activeCooldown * stats.skillCooldownMul;

            // Hiệu ứng tức thời theo từng nhân vật
            if (pilotId == PilotId.LinhBang)
            {
                HullHeat = 0f;
                Overheated = false;
            }
            else if (pilotId == PilotId.SonRung)
            {
                TurboEnergy = Mathf.Min(stats.turboCapacity, TurboEnergy + stats.turboCapacity * 0.42f);
                if (Rb != null) Rb.AddForce(transform.forward * 14f, ForceMode.VelocityChange);
            }
            else if (pilotId == PilotId.KhaiLua)
            {
                HullHeat = 0f;
                Overheated = false;
                if (Rb != null) Rb.AddForce(transform.forward * 11f, ForceMode.VelocityChange);
            }
            else if (pilotId == PilotId.MyCat)
            {
                TurboEnergy = Mathf.Min(stats.turboCapacity, TurboEnergy + stats.turboCapacity * 0.25f);
            }

            if (isPlayer) TerraSoundSynth.SkillActivate();
            return true;
        }

        public void TriggerBoostPad()
        {
            boostPadBurstTimer = 1.15f;
            TurboEnergy = Mathf.Min(stats.turboCapacity, TurboEnergy + 22f);
            if (Rb != null) Rb.AddForce(transform.forward * 8.5f, ForceMode.VelocityChange);
            if (isPlayer) TerraSoundSynth.TurboEngage();
        }

        public void CollectCrystal()
        {
            crystalsCollected++;
            bonusCoinsEarned += 25;
            TurboEnergy = Mathf.Min(stats.turboCapacity, TurboEnergy + 20f);
            SkillCooldownTimer = Mathf.Max(0f, SkillCooldownTimer - 2.2f);
            if (isPlayer) TerraSoundSynth.CrystalPickup();
        }

        public void UpdateInputs(bool raceLive)
        {
            if (!raceLive || finishedRace)
            {
                inputThrottle = finishedRace ? 0.35f : 0f;
                inputSteer = 0f;
                inputHandbrake = false;
                inputTurbo = false;
                if (finishedRace) UpdateAiPilot();
                return;
            }

            if (isPlayer)
            {
                inputThrottle = TerraInput.Throttle();
                inputSteer = TerraInput.Steer();
                inputHandbrake = TerraInput.HandbrakeHeld();
                inputTurbo = TerraInput.TurboHeld();
                if (TerraInput.SkillTriggered())
                {
                    if (TryActivatePilotSkill())
                        ExpeditionRaceDirector.Instance?.PushPilotRadio(TerraCatalog.Pilots[(int)pilotId].raceCallouts[1]);
                }
                if (TerraInput.RespawnTriggered())
                    SnapToSplineIndex(splineIndex, 0f);
            }
            else
            {
                UpdateAiPilot();
            }
        }

        void UpdateAiPilot()
        {
            if (track == null) return;
            aiLaneSwitchTimer -= Time.deltaTime;
            if (aiLaneSwitchTimer <= 0f)
            {
                aiLaneSwitchTimer = Random.Range(2.2f, 4.8f);
                aiLaneTarget = Random.Range(-track.spec.roadHalfWidth * 0.55f, track.spec.roadHalfWidth * 0.55f);
            }

            int lookIdx = track.WrapIndex(splineIndex + 12);
            Vector3 targetPt = track.GetPoint(lookIdx, aiLaneTarget, 0.5f);
            Vector3 local = transform.InverseTransformPoint(targetPt);
            inputSteer = Mathf.Clamp(local.x / 6.5f, -1f, 1f);

            float cornerAngle = track.CurvatureAt(splineIndex, 14);
            float cornerBrake = cornerAngle > 28f ? 0.72f : (cornerAngle > 16f ? 0.88f : 1.0f);
            inputThrottle = cornerBrake * aiSkillPaceMul;
            inputHandbrake = cornerAngle > 42f && SpeedKmh > 115f;
            inputTurbo = cornerAngle < 10f && TurboEnergy > 45f && !finishedRace;

            if (!finishedRace && SkillCooldownTimer <= 0f && Random.value < 0.008f)
                TryActivatePilotSkill();
        }

        public void SimulatePhysicsStep(float dt, bool canMove)
        {
            if (Rb == null || track == null) return;

            if (SkillActiveTimer > 0f) SkillActiveTimer = Mathf.Max(0f, SkillActiveTimer - dt);
            if (SkillCooldownTimer > 0f) SkillCooldownTimer = Mathf.Max(0f, SkillCooldownTimer - dt);
            if (boostPadBurstTimer > 0f) boostPadBurstTimer = Mathf.Max(0f, boostPadBurstTimer - dt);

            // 1. Kiểm tra 4 tia giảm xóc gầm xe xuống mặt đường
            int hits = 0;
            Vector3 avgNormal = Vector3.zero;
            for (int w = 0; w < 4; w++)
            {
                Vector3 origin = transform.TransformPoint(RayOffsets[w]);
                if (Physics.Raycast(origin, -transform.up, out RaycastHit hit, 1.35f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider.transform.root != transform)
                    {
                        hits++;
                        avgNormal += hit.normal;
                        float compression = Mathf.Clamp01((1.02f - hit.distance) / 0.55f);
                        float damper = Vector3.Dot(Rb.GetPointVelocity(origin), transform.up);
                        float springForce = compression * 9800f - damper * 920f;
                        Rb.AddForceAtPosition(transform.up * Mathf.Max(-1500f, springForce), origin, ForceMode.Force);
                    }
                }
            }

            Grounded = hits > 0;
            if (Grounded)
            {
                avgNormal.Normalize();
                if (airborneTimer > 0.45f)
                {
                    // Pha tiếp đất sau khi bay qua dốc / đồi cát -> Nạp Turbo lớn!
                    float airGain = airborneTimer * 24f * (pilotId == PilotId.MyCat ? 2.0f : 1.0f);
                    TurboEnergy = Mathf.Min(stats.turboCapacity, TurboEnergy + airGain);
                    if (isPlayer && airborneTimer > 0.7f)
                    {
                        int airBonus = Mathf.RoundToInt(airborneTimer * 18f * (pilotId == PilotId.MyCat ? 1.5f : 1f));
                        bonusCoinsEarned += airBonus;
                        ExpeditionRaceDirector.Instance?.TriggerCameraLandingShake(Mathf.Min(1.2f, airborneTimer * 0.75f));
                        ExpeditionRaceDirector.Instance?.ShowStyleToast($"PHA BAY ĐỊA HÌNH +{airBonus} XU!");
                    }
                }
                airborneTimer = 0f;
            }
            else
            {
                airborneTimer += dt;
                totalAirtimeSec += dt;
                // Ổn định thân xe trên không (đặc biệt êm khi bật kỹ năng Mỹ Cát)
                Vector3 upCross = Vector3.Cross(transform.up, Vector3.up);
                Rb.AddTorque(upCross * (IsSkillActive && pilotId == PilotId.MyCat ? 22f : 11f), ForceMode.Acceleration);
                Rb.AddForce(Vector3.down * 16.5f, ForceMode.Acceleration);
            }

            // 2. Cập nhật chỉ số vị trí trên Spline & nhận diện địa hình đặc biệt
            int prevIdx = splineIndex;
            splineIndex = track.FindClosestIndex(transform.position, splineIndex);
            int deltaIdx = track.SignedIndexDelta(prevIdx, splineIndex);
            if (prevIdx > track.sampleCount * 0.72f && splineIndex < track.sampleCount * 0.28f && deltaIdx > 0)
            {
                completedLaps++;
                ExpeditionRaceDirector.Instance?.NotifyLapCompleted(this);
            }
            else if (prevIdx < track.sampleCount * 0.28f && splineIndex > track.sampleCount * 0.72f && deltaIdx < 0)
            {
                completedLaps = Mathf.Max(0, completedLaps - 1);
            }
            totalProgress = completedLaps + (splineIndex / (float)track.sampleCount);

            CurrentSurface = track.surfaceKinds[splineIndex];
            SurfaceAlert = track.surfaceWarnings[splineIndex];

            // Kiểm tra xe đi chệch khỏi lòng đường quá xa -> Kéo nhẹ trở lại hoặc tự động cứu hộ nếu rơi sâu
            Vector3 centerPt = track.positions[splineIndex];
            float lateralDist = Vector3.Distance(new Vector3(transform.position.x, 0f, transform.position.z), new Vector3(centerPt.x, 0f, centerPt.z));
            bool offTrail = lateralDist > track.spec.roadHalfWidth + 1.4f;

            if (transform.position.y < centerPt.y - 14f || lateralDist > track.spec.roadHalfWidth + 24f)
            {
                SnapToSplineIndex(splineIndex, 0f);
                return;
            }
            else if (lateralDist > track.spec.roadHalfWidth + 3.2f && Grounded)
            {
                // Lực hộ lan đàn hồi mềm giữ xe luôn trong hành lang đường đua
                Vector3 toRoad = (centerPt - transform.position);
                toRoad.y = 0f;
                Rb.AddForce(toRoad.normalized * 24f, ForceMode.Acceleration);
            }

            if (!canMove)
            {
                Rb.linearVelocity = new Vector3(0f, Rb.linearVelocity.y, 0f);
                Rb.angularVelocity = Vector3.zero;
                ForwardSpeedMs = 0f;
                return;
            }

            ForwardSpeedMs = Vector3.Dot(Rb.linearVelocity, transform.forward);

            // 3. Xử lý hiệu ứng từng loại mặt địa hình + Nội tại Phi công + Cấp độ Nâng cấp!
            float gripMul = 1.0f;
            float topSpeedMul = 1.0f;

            if (CurrentSurface == SurfaceKind.GlacierIce)
            {
                float iceMitigation = (pilotId == PilotId.LinhBang ? 0.55f : 0f) + stats.hazardResist * 0.38f;
                gripMul = Mathf.Lerp(0.46f, 1.02f, Mathf.Clamp01(iceMitigation));
            }
            else if (CurrentSurface == SurfaceKind.JungleMudWater)
            {
                float mudMitigation = (pilotId == PilotId.SonRung ? 0.75f : 0f) + stats.hazardResist * 0.42f;
                topSpeedMul = Mathf.Lerp(0.76f, 1.0f, Mathf.Clamp01(mudMitigation));
            }
            else if (CurrentSurface == SurfaceKind.SoftSandDune)
            {
                topSpeedMul = pilotId == PilotId.MyCat ? 1.14f : Mathf.Lerp(0.90f, 1.02f, stats.hazardResist);
            }

            if (offTrail) topSpeedMul *= 0.80f;

            // Cơ chế Nhiệt Lượng trên Khe Nứt Dung Nham Miệng Núi Lửa
            if (CurrentSurface == SurfaceKind.MagmaHeatRock && Grounded && !(IsSkillActive && (pilotId == PilotId.LinhBang || pilotId == PilotId.KhaiLua)))
            {
                float heatRate = 26f * (1.15f - stats.hazardResist * 0.72f) * (pilotId == PilotId.KhaiLua ? 0.22f : 1.0f);
                HullHeat = Mathf.Min(100f, HullHeat + heatRate * dt);
                if (HullHeat >= 99f) Overheated = true;
            }
            else
            {
                HullHeat = Mathf.Max(0f, HullHeat - (Overheated ? 34f : 22f) * dt);
                if (HullHeat < 45f) Overheated = false;
            }
            if (Overheated) topSpeedMul *= 0.74f;

            // 4. Kích hoạt Turbo & Kỹ năng Nhân vật [Q]
            IsTurboFiring = inputTurbo && TurboEnergy > 2f && inputThrottle > 0.1f && !Overheated;
            if (IsTurboFiring)
            {
                TurboEnergy = Mathf.Max(0f, TurboEnergy - 26f * dt);
                topSpeedMul *= stats.turboPowerMul;
            }
            else
            {
                float passiveRegen = 4.5f * stats.turboRechargeMul;
                TurboEnergy = Mathf.Min(stats.turboCapacity, TurboEnergy + passiveRegen * dt);
            }

            if (boostPadBurstTimer > 0f) topSpeedMul *= 1.26f;

            if (IsSkillActive)
            {
                if (pilotId == PilotId.LinhBang) { gripMul *= 1.48f; topSpeedMul *= 1.12f; }
                else if (pilotId == PilotId.SonRung) { topSpeedMul *= 1.18f; }
                else if (pilotId == PilotId.KhaiLua) { topSpeedMul *= 1.30f; }
                else if (pilotId == PilotId.MyCat) { topSpeedMul *= 1.20f; gripMul *= 1.25f; }
            }

            // 5. Truyền lực kéo Động Cơ, Đánh Lái & Lực Bám Ngang (Drift nạp Turbo!)
            float effectiveTopSpeed = stats.topSpeed * topSpeedMul * (isPlayer ? 1f : aiSkillPaceMul);
            float effectiveAccel = stats.accel * (IsTurboFiring ? 1.45f : 1.0f) * (IsSkillActive ? 1.28f : 1.0f);

            if (Grounded)
            {
                if (Mathf.Abs(inputThrottle) > 0.02f)
                {
                    float targetMax = inputThrottle > 0f ? effectiveTopSpeed : effectiveTopSpeed * 0.42f;
                    if ((inputThrottle > 0f && ForwardSpeedMs < targetMax) || (inputThrottle < 0f && ForwardSpeedMs > -targetMax))
                    {
                        Vector3 driveDir = Vector3.ProjectOnPlane(transform.forward, avgNormal).normalized;
                        Rb.AddForce(driveDir * (inputThrottle * effectiveAccel), ForceMode.Acceleration);
                    }
                }
                else
                {
                    Rb.linearVelocity = Vector3.Lerp(Rb.linearVelocity, new Vector3(0f, Rb.linearVelocity.y, 0f), dt * 0.85f);
                }

                // Triệt tiêu trượt ngang theo độ bám lốp + Cho phép Drift mượt khi nhấp Space hoặc cua gắt
                float lateralVel = Vector3.Dot(Rb.linearVelocity, transform.right);
                IsDrifting = (inputHandbrake || (Mathf.Abs(lateralVel) > 5.5f && Mathf.Abs(inputSteer) > 0.55f)) && SpeedKmh > 45f;
                float latGripFactor = (inputHandbrake ? 0.34f : 1.0f) * gripMul * (stats.grip / 8.2f);
                Rb.AddForce(-transform.right * (lateralVel * Mathf.Clamp(latGripFactor * 7.2f, 1.8f, 14f)), ForceMode.Acceleration);

                if (IsDrifting)
                {
                    float distStep = Mathf.Abs(ForwardSpeedMs) * dt;
                    totalDriftMeters += distStep;
                    float driftCharge = distStep * 0.55f * stats.turboRechargeMul * (pilotId == PilotId.SonRung ? 1.25f : 1f);
                    TurboEnergy = Mathf.Min(stats.turboCapacity, TurboEnergy + driftCharge);
                }

                // Đánh lái thân xe mượt mà
                float speedSteerScale = Mathf.Clamp01(Mathf.Abs(ForwardSpeedMs) / 6f);
                float dirSign = ForwardSpeedMs >= -0.5f ? 1f : -1f;
                float yawRate = inputSteer * (82f + stats.grip * 3.8f) * (inputHandbrake ? 1.28f : 1f) * speedSteerScale * dirSign;
                Rb.MoveRotation(Rb.rotation * Quaternion.Euler(0f, yawRate * dt, 0f));

                // Lực ép khí động học giúp xe bám đằm mặt dốc đồi cát & miệng núi lửa
                Rb.AddForce(-avgNormal * (8.5f + Mathf.Abs(ForwardSpeedMs) * 0.28f), ForceMode.Acceleration);
            }

            // Chống lật xe & tự cứu hộ cho AI nếu kẹt
            Vector3 eul = transform.eulerAngles;
            float roll = Mathf.DeltaAngle(0f, eul.z);
            float pitch = Mathf.DeltaAngle(0f, eul.x);
            if (Mathf.Abs(roll) > 48f || Mathf.Abs(pitch) > 52f)
            {
                Quaternion upright = Quaternion.Euler(Mathf.Clamp(pitch, -30f, 30f), eul.y, Mathf.Clamp(roll, -25f, 25f));
                Rb.MoveRotation(Quaternion.Slerp(Rb.rotation, upright, dt * 8f));
            }

            if (!isPlayer && canMove)
            {
                if (Mathf.Abs(ForwardSpeedMs) < 2.2f)
                {
                    stuckTimer += dt;
                    if (stuckTimer > 2.6f) { SnapToSplineIndex(splineIndex + 2, aiLaneTarget * 0.5f); stuckTimer = 0f; }
                }
                else stuckTimer = 0f;
            }
        }

        void Update()
        {
            if (visual != null)
            {
                float wheelDeg = (ForwardSpeedMs / 0.46f) * Mathf.Rad2Deg * Time.deltaTime;
                float steerVis = inputSteer * 28f;
                float bodyPitch = Grounded ? -inputThrottle * 2.4f : -6f;
                float bodyRoll = -inputSteer * Mathf.Clamp01(SpeedKmh / 140f) * 4.5f;
                bool flame = IsTurboFiring || boostPadBurstTimer > 0f || (IsSkillActive && pilotId == PilotId.KhaiLua);
                visual.AnimateDriving(wheelDeg, steerVis, bodyPitch, bodyRoll, flame, IsTurboFiring ? 1.25f : 1.0f, IsSkillActive);
            }

            if (engineAudio != null)
            {
                float ratio = Mathf.Clamp01(SpeedKmh / 185f);
                engineAudio.pitch = Mathf.Lerp(0.72f, 2.15f, ratio) + (IsTurboFiring ? 0.28f : 0f);
                engineAudio.volume = (0.18f + ratio * 0.22f) * ExpeditionProfile.Data.sfxVolume;
            }

            if (sprayL != null && sprayR != null)
            {
                float rate = (Grounded && SpeedKmh > 25f) ? (IsDrifting || CurrentSurface == SurfaceKind.JungleMudWater ? 55f : 22f) : 0f;
                var emL = sprayL.emission; emL.rateOverTime = rate;
                var emR = sprayR.emission; emR.rateOverTime = rate;
            }
        }

        void OnTriggerEnter(Collider other)
        {
            var item = other.GetComponent<TrackInteractiveItem>();
            if (item == null || !item.TryConsume()) return;
            if (item.isBoostPad) TriggerBoostPad();
            else if (item.isCrystal) CollectCrystal();
        }

        public void SnapToSplineIndex(int idx, float lateralOffset)
        {
            if (track == null) return;
            int w = track.WrapIndex(idx);
            Vector3 pos = track.GetPoint(w, lateralOffset, 0.65f);
            if (Physics.Raycast(pos + Vector3.up * 5f, Vector3.down, out RaycastHit hit, 14f, ~0, QueryTriggerInteraction.Ignore))
                pos.y = hit.point.y + 0.12f;

            transform.position = pos;
            transform.rotation = Quaternion.LookRotation(track.forwards[w], Vector3.up);
            if (Rb != null)
            {
                Rb.position = pos;
                Rb.rotation = transform.rotation;
                Rb.linearVelocity = Vector3.zero;
                Rb.angularVelocity = Vector3.zero;
            }
        }
    }
}
