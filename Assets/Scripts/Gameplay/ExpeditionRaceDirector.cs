using System.Collections.Generic;
using UnityEngine;

namespace TerraRush
{
    public struct ExpeditionFinishSummary
    {
        public int playerRank;
        public int totalRacers;
        public float totalTime;
        public float bestLap;
        public int baseRankCoins;
        public int styleAndCrystalCoins;
        public int totalCoinsAwarded;
        public int crystalsAwarded;
        public bool isNewRecord;
    }

    public class ExpeditionRaceDirector : MonoBehaviour
    {
        public static ExpeditionRaceDirector Instance { get; private set; }

        public bool InRaceMode { get; private set; }
        public bool IsPaused { get; private set; }
        public bool RaceStarted { get; private set; }
        public bool RaceCompleted { get; private set; }
        public float CountdownTimer { get; private set; }
        public float RaceElapsed { get; private set; }
        public int TargetLaps { get; private set; } = 2;

        public BiomeSplineTrack ActiveTrack { get; private set; }
        public ExpeditionRigPhysics PlayerRig { get; private set; }
        public readonly List<ExpeditionRigPhysics> Racers = new List<ExpeditionRigPhysics>();
        public readonly List<ExpeditionRigPhysics> Standings = new List<ExpeditionRigPhysics>();

        public string ActiveToast { get; private set; } = "";
        public float ActiveToastTimer { get; private set; }
        public string PilotRadioLine { get; private set; } = "";
        public float PilotRadioTimer { get; private set; }
        public ExpeditionFinishSummary LastSummary { get; private set; }

        ExpeditionBaseCamp3D baseCamp;
        GameObject currentBiomeWorld;
        ParticleSystem currentWeatherPs;
        Light directionalSun;
        int lastCountdownBeep = 99;

        // Điều khiển Camera Đua Xe 4 chế độ + Rung chấn tiếp đất
        int camMode = 0; // 0=Đuôi Chuẩn, 1=Toàn Cảnh Xa, 2=Nắp Capo, 3=Điện Ảnh Nghiêng
        float camShake;
        Vector3 smoothCamPos;
        Quaternion smoothCamRot = Quaternion.identity;

        static readonly string[] RivalCallSigns =
        {
            "SÓI TUYẾT K-7", "BÁO RỪNG XANH", "PHƯỢNG LỬA V8", "BÃO CÁT ĐỎ", "TIA CHỚP ĐỊA CỰC"
        };

        void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 120;
            ExpeditionProfile.Load();
            TerraSoundSynth.EnsureInitialized();

            EnsureMainCameraAndSun();
            baseCamp = gameObject.AddComponent<ExpeditionBaseCamp3D>();
            baseCamp.EnsureBuilt();
            EnterBaseCampHub();
        }

        public ExpeditionBaseCamp3D BaseCamp => baseCamp;

        void EnsureMainCameraAndSun()
        {
            if (Camera.main == null)
            {
                var cGo = new GameObject("Main Camera");
                cGo.tag = "MainCamera";
                var cam = cGo.AddComponent<Camera>();
                cam.nearClipPlane = 0.25f;
                cam.farClipPlane = 1600f;
                cGo.AddComponent<AudioListener>();
            }
            else
            {
                Camera.main.farClipPlane = 1600f;
            }

            var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            foreach (var l in lights)
            {
                if (l.type == LightType.Directional) { directionalSun = l; break; }
            }
            if (directionalSun == null)
            {
                var sGo = new GameObject("DirectionalSun");
                directionalSun = sGo.AddComponent<Light>();
                directionalSun.type = LightType.Directional;
            }
            directionalSun.shadows = LightShadows.Soft;
        }

        public void EnterBaseCampHub()
        {
            ClearBiomeRaceWorld();
            InRaceMode = false;
            IsPaused = false;
            RaceStarted = false;
            RaceCompleted = false;
            Time.timeScale = 1f;

            directionalSun.color = new Color(0.92f, 0.96f, 1f);
            directionalSun.intensity = 1.25f;
            directionalSun.transform.rotation = Quaternion.Euler(44f, -32f, 0f);

            baseCamp.SetVisible(true);
            TerraSoundSynth.PlayTheme(0);
        }

        public void LaunchExpeditionRace(BiomeId biome)
        {
            ExpeditionProfile.CurrentBiome = biome;
            ClearBiomeRaceWorld();
            baseCamp.SetVisible(false);

            var spec = BiomeBlueprints.Get(biome);
            ApplyBiomeAtmosphere(spec);

            ActiveTrack = new BiomeSplineTrack(spec, 48);
            currentBiomeWorld = BiomeWorldGenerator.BuildBiomeWorld(ActiveTrack, out _, out currentWeatherPs);

            TargetLaps = Mathf.Clamp(ExpeditionProfile.Data.lapCount, 1, 4);
            camMode = Mathf.Clamp(ExpeditionProfile.Data.cameraMode, 0, 3);
            SpawnExpeditionGrid(spec);

            InRaceMode = true;
            IsPaused = false;
            RaceStarted = false;
            RaceCompleted = false;
            CountdownTimer = 3.5f;
            RaceElapsed = 0f;
            lastCountdownBeep = 4;
            Time.timeScale = 1f;

            var pilot = TerraCatalog.Pilots[(int)ExpeditionProfile.CurrentPilot];
            PushPilotRadio(pilot.raceCallouts[0]);
            TerraSoundSynth.PlayTheme((int)biome + 1);

            // Đặt camera ngay sau đuôi xe người chơi trước giờ xuất phát
            if (PlayerRig != null && Camera.main != null)
            {
                smoothCamPos = PlayerRig.transform.position - PlayerRig.transform.forward * 7.8f + Vector3.up * 3.2f;
                smoothCamRot = Quaternion.LookRotation(PlayerRig.transform.position + Vector3.up * 1.2f - smoothCamPos);
                Camera.main.transform.SetPositionAndRotation(smoothCamPos, smoothCamRot);
            }
        }

        void ApplyBiomeAtmosphere(BiomeTrackSpec spec)
        {
            RenderSettings.skybox = TerraShaderBank.ProceduralSky(spec.skyTop, spec.skyHorizon, spec.skyBottom);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = spec.fogColor;
            RenderSettings.fogStartDistance = spec.fogStart;
            RenderSettings.fogEndDistance = spec.fogEnd;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = spec.ambientSky;
            RenderSettings.ambientEquatorColor = spec.ambientEquator;
            RenderSettings.ambientGroundColor = spec.ambientGround;

            if (directionalSun != null)
            {
                directionalSun.color = spec.sunColor;
                directionalSun.intensity = spec.sunIntensity;
                directionalSun.transform.rotation = Quaternion.Euler(spec.sunEuler);
            }
        }

        void SpawnExpeditionGrid(BiomeTrackSpec spec)
        {
            Racers.Clear();
            Standings.Clear();

            int totalRacers = 6; // Người chơi + 5 đối thủ viễn chinh
            int diff = Mathf.Clamp(ExpeditionProfile.Data.aiDifficulty, 0, 2);
            float baseAiPace = diff == 0 ? 0.84f : (diff == 1 ? 0.94f : 1.03f);

            int playerAvgLv = 1;
            var pLevels = ExpeditionProfile.GetLevels(ExpeditionProfile.CurrentRig);
            int sumLv = 0;
            for (int i = 0; i < pLevels.Length; i++) sumLv += pLevels[i];
            playerAvgLv = Mathf.Clamp(Mathf.RoundToInt(sumLv / 5f), 1, 5);

            for (int slot = 0; slot < totalRacers; slot++)
            {
                bool isPlayer = (slot == totalRacers - 1); // Xuất phát hàng cuối để vượt mặt kịch tính!
                int row = slot / 2;
                float lane = (slot % 2 == 0) ? -3.1f : 3.1f;
                int startSample = ActiveTrack.WrapIndex(ActiveTrack.sampleCount - 5 - row * 4);

                var rigGo = new GameObject(isPlayer ? "Player_ExpeditionRig" : "Rival_Rig_" + slot);
                rigGo.transform.SetParent(currentBiomeWorld.transform, false);
                var phys = rigGo.AddComponent<ExpeditionRigPhysics>();

                if (isPlayer)
                {
                    phys.Initialize(
                        ExpeditionProfile.Data.commanderName,
                        true,
                        ExpeditionProfile.CurrentRig,
                        ExpeditionProfile.CurrentPilot,
                        ExpeditionProfile.GetLivery(ExpeditionProfile.CurrentRig),
                        pLevels,
                        ActiveTrack,
                        1f);
                    PlayerRig = phys;
                }
                else
                {
                    RigId aiRig = (RigId)((slot + (int)spec.id) % TerraCatalog.Rigs.Length);
                    PilotId aiPilot = (PilotId)((slot + 1) % TerraCatalog.Pilots.Length);
                    LiveryPreset aiLiv = TerraCatalog.Liveries[(slot * 2 + 1) % TerraCatalog.Liveries.Length];
                    int aiLv = Mathf.Clamp(playerAvgLv + (diff - 1), 1, 5);
                    int[] aiLevels = { aiLv, aiLv, aiLv, aiLv, aiLv };
                    float pace = baseAiPace + (slot * 0.022f);
                    phys.Initialize(RivalCallSigns[slot % RivalCallSigns.Length], false, aiRig, aiPilot, aiLiv, aiLevels, ActiveTrack, pace);
                }

                phys.SnapToSplineIndex(startSample, lane);
                phys.splineIndex = startSample;
                phys.completedLaps = -1; // Đứng ngay trước vạch xuất phát -> cán vạch đầu tiên lên Lap 0!
                Racers.Add(phys);
                Standings.Add(phys);
            }

            Physics.SyncTransforms();
        }

        public void ClearBiomeRaceWorld()
        {
            Racers.Clear();
            Standings.Clear();
            PlayerRig = null;
            ActiveTrack = null;
            currentWeatherPs = null;
            if (currentBiomeWorld != null)
            {
                if (Application.isPlaying) Destroy(currentBiomeWorld);
                else DestroyImmediate(currentBiomeWorld);
                currentBiomeWorld = null;
            }
        }

        public void TogglePause()
        {
            if (!InRaceMode || RaceCompleted) return;
            IsPaused = !IsPaused;
            Time.timeScale = IsPaused ? 0f : 1f;
        }

        public void CycleCameraMode()
        {
            camMode = (camMode + 1) % 4;
            ExpeditionProfile.Data.cameraMode = camMode;
            ExpeditionProfile.Save();
            string[] labels = { "CAMERA ĐUÔI XE", "CAMERA TOÀN CẢNH", "CAMERA NẮP CAPO", "CAMERA ĐIỆN ẢNH" };
            ShowStyleToast(labels[camMode]);
        }

        public void ShowStyleToast(string msg)
        {
            ActiveToast = msg;
            ActiveToastTimer = 2.2f;
        }

        public void PushPilotRadio(string line)
        {
            PilotRadioLine = line;
            PilotRadioTimer = 4.2f;
        }

        public void TriggerCameraLandingShake(float amount)
        {
            camShake = Mathf.Max(camShake, amount);
        }

        public void NotifyLapCompleted(ExpeditionRigPhysics racer)
        {
            if (racer.completedLaps == 0)
            {
                racer.currentLapStart = RaceElapsed;
                return;
            }

            float lapDur = RaceElapsed - racer.currentLapStart;
            racer.currentLapStart = RaceElapsed;
            if (lapDur > 3f && (racer.bestLapTime <= 0.01f || lapDur < racer.bestLapTime))
                racer.bestLapTime = lapDur;

            if (racer.completedLaps >= TargetLaps && !racer.finishedRace)
            {
                racer.finishedRace = true;
                racer.finishTime = RaceElapsed;
                if (racer.isPlayer)
                    CompletePlayerExpedition();
            }
            else if (racer.isPlayer && racer.completedLaps == TargetLaps - 1)
            {
                ShowStyleToast("VÒNG CUỐI CÙNG — BỨT PHÁ!");
                PushPilotRadio(TerraCatalog.Pilots[(int)racer.pilotId].raceCallouts[2]);
            }
        }

        void CompletePlayerExpedition()
        {
            RaceCompleted = true;
            SortStandings();
            int rank = GetPlayerRank();

            int[] rankRewards = { 650, 460, 340, 240, 180, 140 };
            int baseReward = rankRewards[Mathf.Clamp(rank - 1, 0, rankRewards.Length - 1)];
            int driftReward = Mathf.RoundToInt(PlayerRig.totalDriftMeters * 0.25f);
            int extraCoins = PlayerRig.bonusCoinsEarned + driftReward;
            int totalCoins = baseReward + extraCoins;
            int earnedCrystals = Mathf.Max(1, PlayerRig.crystalsCollected / 2 + (rank == 1 ? 3 : 1));

            ExpeditionProfile.AddRewards(totalCoins, earnedCrystals, ActiveTrack.spec.id, rank,
                PlayerRig.finishTime, PlayerRig.bestLapTime, out bool newRecord);

            LastSummary = new ExpeditionFinishSummary
            {
                playerRank = rank,
                totalRacers = Racers.Count,
                totalTime = PlayerRig.finishTime,
                bestLap = PlayerRig.bestLapTime > 0.1f ? PlayerRig.bestLapTime : PlayerRig.finishTime / Mathf.Max(1, TargetLaps),
                baseRankCoins = baseReward,
                styleAndCrystalCoins = extraCoins,
                totalCoinsAwarded = totalCoins,
                crystalsAwarded = earnedCrystals,
                isNewRecord = newRecord
            };

            TerraSoundSynth.VictoryFanfare();
        }

        public int GetPlayerRank()
        {
            for (int i = 0; i < Standings.Count; i++)
                if (Standings[i] == PlayerRig) return i + 1;
            return 1;
        }

        void SortStandings()
        {
            Standings.Sort((a, b) =>
            {
                if (a.finishedRace && b.finishedRace) return a.finishTime.CompareTo(b.finishTime);
                if (a.finishedRace != b.finishedRace) return a.finishedRace ? -1 : 1;
                return b.totalProgress.CompareTo(a.totalProgress);
            });
        }

        void Update()
        {
            if (!InRaceMode) return;

            if (TerraInput.EscapeTriggered() && !RaceCompleted)
            {
                TogglePause();
                return;
            }
            if (IsPaused) return;

            if (TerraInput.CameraSwitchTriggered())
                CycleCameraMode();

            if (!RaceStarted)
            {
                CountdownTimer -= Time.deltaTime;
                int ceilStep = Mathf.CeilToInt(CountdownTimer);
                if (ceilStep >= 1 && ceilStep <= 3 && ceilStep < lastCountdownBeep)
                {
                    lastCountdownBeep = ceilStep;
                    TerraSoundSynth.BeepCount();
                }
                if (CountdownTimer <= 0f)
                {
                    RaceStarted = true;
                    TerraSoundSynth.BeepGo();
                    ShowStyleToast("XUẤT KÍCH VIỄN CHINH!");
                }
            }
            else if (!RaceCompleted)
            {
                RaceElapsed += Time.deltaTime;
            }

            if (ActiveToastTimer > 0f) ActiveToastTimer -= Time.deltaTime;
            if (PilotRadioTimer > 0f) PilotRadioTimer -= Time.deltaTime;

            for (int i = 0; i < Racers.Count; i++)
                Racers[i].UpdateInputs(RaceStarted);

            SortStandings();

            // Đặt cụm hạt thời tiết đi theo người chơi
            if (currentWeatherPs != null && PlayerRig != null)
                currentWeatherPs.transform.position = PlayerRig.transform.position + Vector3.up * 16f;
        }

        void FixedUpdate()
        {
            if (!InRaceMode || IsPaused) return;
            float dt = Time.fixedDeltaTime;
            for (int i = 0; i < Racers.Count; i++)
                Racers[i].SimulatePhysicsStep(dt, RaceStarted);
        }

        void LateUpdate()
        {
            if (!InRaceMode || PlayerRig == null || Camera.main == null) return;

            var cam = Camera.main;
            Transform t = PlayerRig.transform;
            Vector3 flatFwd = t.forward;
            flatFwd.y = Mathf.Clamp(flatFwd.y, -0.35f, 0.35f);
            flatFwd.Normalize();

            Vector3 desiredPos;
            Vector3 lookPt;
            float baseFov = 60f;

            if (RaceCompleted)
            {
                // Góc quay vòng chiến thắng quanh đầu xe khi cán đích!
                float ang = Time.time * 38f * Mathf.Deg2Rad;
                desiredPos = t.position + new Vector3(Mathf.Sin(ang) * 6.8f, 2.5f, Mathf.Cos(ang) * 6.8f);
                lookPt = t.position + Vector3.up * 1.0f;
            }
            else if (camMode == 2)
            {
                // Góc Nắp Capo Tốc Độ Cao
                desiredPos = t.TransformPoint(new Vector3(0f, 1.48f, 0.85f));
                lookPt = desiredPos + t.forward * 24f;
                smoothCamPos = desiredPos;
                smoothCamRot = Quaternion.LookRotation(lookPt - desiredPos, t.up);
                cam.transform.SetPositionAndRotation(smoothCamPos, smoothCamRot);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 68f + (PlayerRig.IsTurboFiring ? 12f : 0f), Time.deltaTime * 8f);
                return;
            }
            else if (camMode == 1)
            {
                desiredPos = t.position - flatFwd * 10.2f + Vector3.up * 4.3f;
                lookPt = t.position + flatFwd * 5.5f + Vector3.up * 1.3f;
                baseFov = 62f;
            }
            else if (camMode == 3)
            {
                desiredPos = t.position - flatFwd * 7.2f + t.right * 1.65f + Vector3.up * 2.55f;
                lookPt = t.position + flatFwd * 6.5f + Vector3.up * 1.1f;
                baseFov = 64f;
            }
            else
            {
                desiredPos = t.position - flatFwd * 7.5f + Vector3.up * 2.95f;
                lookPt = t.position + flatFwd * 5.2f + Vector3.up * 1.25f;
            }

            smoothCamPos = Vector3.Lerp(smoothCamPos, desiredPos, Time.deltaTime * 10.5f);
            Quaternion wantRot = Quaternion.LookRotation(lookPt - smoothCamPos, Vector3.up);
            smoothCamRot = Quaternion.Slerp(smoothCamRot, wantRot, Time.deltaTime * 11f);

            Vector3 shakeOffset = Vector3.zero;
            if (camShake > 0.01f)
            {
                camShake = Mathf.Max(0f, camShake - Time.deltaTime * 2.8f);
                shakeOffset = Random.insideUnitSphere * (camShake * 0.28f);
            }

            cam.transform.SetPositionAndRotation(smoothCamPos + shakeOffset, smoothCamRot);
            float speedRatio = Mathf.Clamp01(PlayerRig.SpeedKmh / 185f);
            float targetFov = baseFov + speedRatio * 10f + (PlayerRig.IsTurboFiring ? 9f : 0f) + (PlayerRig.IsSkillActive ? 5f : 0f);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, Time.deltaTime * 7f);
        }
    }
}
