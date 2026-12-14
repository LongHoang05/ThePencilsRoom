using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace ThePencilRoom.Mansion.Editor
{
    /// <summary>
    /// Non-destructive editor setup for Doctor AI, WPS1 sword grip, AnimatorController,
    /// multiple Patrol Routes, Hiding Spots, Door NavMeshObstacles, and baked NavMeshSurface in MansionMap.unity.
    /// Does NOT touch SampleScene.unity or overwrite user-placed decorations in MansionMap.unity.
    /// </summary>
    public static class MansionDoctorSetup
    {
        private const string ScenePath = "Assets/Scenes/MansionMap.unity";
        private const string DoctorModelPath = "Assets/Art/Mansion/Models/Doctor.glb";
        private const string SwordModelPath = "Assets/Art/Mansion/Models/WPS1.fbx";
        private const string SwordTexturePath = "Assets/Art/Mansion/Models/wps.png";
        private const string SwordMatPath = "Assets/Art/Mansion/M_Mansion_WPS1_Sword.mat";
        private const string AnimatorPath = "Assets/Art/Mansion/AC_Doctor.controller";
        private const string AvatarPath = "Assets/Art/Mansion/Avatar_Doctor.asset";
        private const string DoctorPrefabPath = "Assets/Prefabs/Mansion/Doctor_AI.prefab";

        [MenuItem("Tools/The Pencil Room/Setup Doctor AI & NavMesh in MansionMap")]
        public static void SetupDoctorInMansionMap()
        {
            var activeScene = EditorSceneManager.GetActiveScene();
            if (activeScene.path != ScenePath)
                activeScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            SetupDoctorInActiveScene(
                desiredSpawnPos: new Vector3(-0.8f, 0f, -3.5f),
                customRouteFactory: null,
                saveScene: true);
        }

        public static void SetupDoctorInActiveScene(
            Vector3 desiredSpawnPos,
            System.Func<Transform, List<MansionPatrolRoute>> customRouteFactory,
            bool saveScene)
        {
            var activeScene = EditorSceneManager.GetActiveScene();

            EnsureDir("Assets/Art/Mansion");
            EnsureDir("Assets/Prefabs/Mansion");

            // 1. Build AnimatorController from Doctor.glb clips
            var controller = BuildDoctorAnimatorController();

            // 2. Build URP material for WPS1 sword
            var swordMat = GetOrCreateSwordMaterial();

            // 3. Configure MansionDoors (ignore DoorLeaf during NavMesh bake, carve only when locked)
            ConfigureMansionDoorsForNavMesh();

            // 4. Configure default Humanoid NavMesh agent settings for smooth doorways & stairs
            ConfigureNavMeshAgentSettings(radius: 0.34f, height: 1.95f, maxSlope: 50f, stepHeight: 0.45f);

            // 5. Create/replace clean DoctorAI_Root without touching user decorations or existing map geometry
            var existingRoot = GameObject.Find("DoctorAI_Root");
            if (existingRoot != null)
                Object.DestroyImmediate(existingRoot);

            var aiRoot = new GameObject("DoctorAI_Root").transform;

            // 6. Build NavMeshSurface and bake across Floor 1, Stairs, and Floor 2
            var navGo = new GameObject("MansionNavMesh");
            navGo.transform.SetParent(aiRoot, false);
            var surface = navGo.AddComponent<NavMeshSurface>();
            surface.agentTypeID = 0;
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.overrideVoxelSize = true;
            surface.voxelSize = 0.08f;
            surface.overrideTileSize = true;
            surface.tileSize = 64;
            surface.BuildNavMesh();

            // 7. Build multiple Patrol Routes
            var routesRoot = new GameObject("PatrolRoutes_Root").transform;
            routesRoot.SetParent(aiRoot, false);
            var routes = customRouteFactory != null ? customRouteFactory(routesRoot) : BuildPatrolRoutes(routesRoot);

            // 8. Reuse existing interactive MansionHidingSpots in scene if present;
            // only create fallback hiding spots if none exist.
            var existingHidingSpots = Object.FindObjectsByType<MansionHidingSpot>();
            if (existingHidingSpots == null || existingHidingSpots.Length == 0)
            {
                var hidingRoot = new GameObject("HidingSpots_Root").transform;
                hidingRoot.SetParent(aiRoot, false);
                BuildHidingSpots(hidingRoot);
            }

            // 9. Build Doctor AI with WPS1 sword in right hand & save prefab
            Vector3 spawnPos = desiredSpawnPos;
            if (NavMesh.SamplePosition(spawnPos, out NavMeshHit navHit, 3.0f, NavMesh.AllAreas))
                spawnPos = navHit.position;

            var doctorGo = BuildDoctorGameObject(controller, swordMat, spawnPos, routes);
            doctorGo.transform.SetParent(aiRoot, true);

            // Save reusable Doctor_AI prefab (clear scene-specific route refs on prefab copy cleanly)
            var prefabRoot = BuildDoctorGameObject(controller, swordMat, Vector3.zero, null);
            PrefabUtility.SaveAsPrefabAsset(prefabRoot, DoctorPrefabPath);
            Object.DestroyImmediate(prefabRoot);

            // 10. Example droppable physics prop with MansionSoundEmitter (ObjectDrop on collision)
            BuildSampleNoiseProp(aiRoot);

            if (saveScene)
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
                EditorSceneManager.SaveScene(activeScene, ScenePath);
                AssetDatabase.SaveAssets();
            }

            Debug.Log($"[MansionDoctorSetup] Doctor AI (5 systems + 8-state FSM + WPS1 sword + {routes.Count} patrol routes + baked NavMesh) configured cleanly!");
        }

        private static AnimatorController BuildDoctorAnimatorController()
        {
            var allAssets = AssetDatabase.LoadAllAssetsAtPath(DoctorModelPath);
            var validClips = new List<AnimationClip>();
            foreach (var obj in allAssets)
            {
                if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    validClips.Add(clip);
            }

            // Doctor.glb contains both static bind-pose exports ("Walking", "Running", "RunFast" with 0 motion)
            // and the real animated exports ("Walking.001", "Running.001", "RunFast.001", "Idle").
            // Pick the clip matching each keyword that actually has real bone motion!
            AnimationClip clipIdle = PickAnimatedClip(validClips, "Idle");
            AnimationClip clipWalk = PickAnimatedClip(validClips, "Walking");
            AnimationClip clipRun = PickAnimatedClip(validClips, "Running");
            AnimationClip clipRunFast = PickAnimatedClip(validClips, "RunFast");

            if (clipRun == null) clipRun = clipRunFast ?? clipWalk;
            if (clipRunFast == null) clipRunFast = clipRun ?? clipWalk;

            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimatorPath) != null)
                AssetDatabase.DeleteAsset(AnimatorPath);

            var controller = AnimatorController.CreateAnimatorControllerAtPath(AnimatorPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsRunning", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsFastRunning", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Catch", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("StateId", AnimatorControllerParameterType.Int);

            var sm = controller.layers[0].stateMachine;

            var stIdle = sm.AddState("Idle", new Vector3(240, 60, 0));
            stIdle.motion = clipIdle;
            sm.defaultState = stIdle;

            var stWalk = sm.AddState("Walking", new Vector3(500, 60, 0));
            stWalk.motion = clipWalk;

            var stRun = sm.AddState("Running", new Vector3(500, 170, 0));
            stRun.motion = clipRun;

            var stRunFast = sm.AddState("RunFast", new Vector3(240, 170, 0));
            stRunFast.motion = clipRunFast;

            // Catch state (uses Idle base pose while DoctorAnimationDriver plays procedural sword slash;
            // can also be swapped with any custom Attack/Catch clip later in Animator!)
            var stCatch = sm.AddState("Catch", new Vector3(240, 280, 0));
            stCatch.motion = clipIdle;

            // Idle <-> Walking
            var tIdleToWalk = stIdle.AddTransition(stWalk);
            tIdleToWalk.hasExitTime = false; tIdleToWalk.duration = 0.14f;
            tIdleToWalk.AddCondition(AnimatorConditionMode.Greater, 0.15f, "Speed");

            var tWalkToIdle = stWalk.AddTransition(stIdle);
            tWalkToIdle.hasExitTime = false; tWalkToIdle.duration = 0.16f;
            tWalkToIdle.AddCondition(AnimatorConditionMode.Less, 0.12f, "Speed");

            // Walking <-> Running
            var tWalkToRun = stWalk.AddTransition(stRun);
            tWalkToRun.hasExitTime = false; tWalkToRun.duration = 0.12f;
            tWalkToRun.AddCondition(AnimatorConditionMode.If, 0f, "IsRunning");

            var tRunToWalk = stRun.AddTransition(stWalk);
            tRunToWalk.hasExitTime = false; tRunToWalk.duration = 0.14f;
            tRunToWalk.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsRunning");

            var tRunToIdle = stRun.AddTransition(stIdle);
            tRunToIdle.hasExitTime = false; tRunToIdle.duration = 0.16f;
            tRunToIdle.AddCondition(AnimatorConditionMode.Less, 0.12f, "Speed");

            // Running <-> RunFast
            var tRunToFast = stRun.AddTransition(stRunFast);
            tRunToFast.hasExitTime = false; tRunToFast.duration = 0.10f;
            tRunToFast.AddCondition(AnimatorConditionMode.If, 0f, "IsFastRunning");

            var tFastToRun = stRunFast.AddTransition(stRun);
            tFastToRun.hasExitTime = false; tFastToRun.duration = 0.14f;
            tFastToRun.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsFastRunning");
            tFastToRun.AddCondition(AnimatorConditionMode.If, 0f, "IsRunning");

            var tFastToWalk = stRunFast.AddTransition(stWalk);
            tFastToWalk.hasExitTime = false; tFastToWalk.duration = 0.16f;
            tFastToWalk.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsFastRunning");
            tFastToWalk.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsRunning");
            tFastToWalk.AddCondition(AnimatorConditionMode.Greater, 0.15f, "Speed");

            var tFastToIdle = stRunFast.AddTransition(stIdle);
            tFastToIdle.hasExitTime = false; tFastToIdle.duration = 0.16f;
            tFastToIdle.AddCondition(AnimatorConditionMode.Less, 0.12f, "Speed");

            // Direct Idle -> RunFast for instant Chase burst
            var tIdleToFast = stIdle.AddTransition(stRunFast);
            tIdleToFast.hasExitTime = false; tIdleToFast.duration = 0.10f;
            tIdleToFast.AddCondition(AnimatorConditionMode.If, 0f, "IsFastRunning");
            tIdleToFast.AddCondition(AnimatorConditionMode.Greater, 0.15f, "Speed");

            // AnyState -> Catch
            var tAnyCatch = sm.AddAnyStateTransition(stCatch);
            tAnyCatch.hasExitTime = false; tAnyCatch.duration = 0.08f;
            tAnyCatch.AddCondition(AnimatorConditionMode.If, 0f, "Catch");

            // Catch -> Idle when movement resumes (after ResetAI)
            var tCatchToWalk = stCatch.AddTransition(stWalk);
            tCatchToWalk.hasExitTime = false; tCatchToWalk.duration = 0.15f;
            tCatchToWalk.AddCondition(AnimatorConditionMode.Greater, 0.15f, "Speed");

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static AnimationClip PickAnimatedClip(List<AnimationClip> clips, string namePrefix)
        {
            AnimationClip best = null;
            float bestMotion = -1f;
            foreach (var c in clips)
            {
                if (!c.name.StartsWith(namePrefix, System.StringComparison.OrdinalIgnoreCase))
                    continue;

                float motion = MeasureClipBoneMotion(c);
                if (motion > bestMotion)
                {
                    bestMotion = motion;
                    best = c;
                }
            }
            return best;
        }

        private static float MeasureClipBoneMotion(AnimationClip clip)
        {
            if (clip == null) return 0f;
            var bindings = AnimationUtility.GetCurveBindings(clip);
            float maxDelta = 0f;
            for (int i = 0; i < bindings.Length; i++)
            {
                var b = bindings[i];
                if (!b.path.Contains("UpLeg") && !b.path.Contains("Arm") && !b.path.Contains("Hips"))
                    continue;
                var curve = AnimationUtility.GetEditorCurve(clip, b);
                if (curve == null || curve.length < 2) continue;
                float minV = float.MaxValue, maxV = float.MinValue;
                for (int k = 0; k < curve.length; k++)
                {
                    float v = curve[k].value;
                    if (v < minV) minV = v;
                    if (v > maxV) maxV = v;
                }
                float d = maxV - minV;
                if (d > maxDelta) maxDelta = d;
            }
            return maxDelta;
        }

        private static Material GetOrCreateSwordMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(SwordMatPath);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(SwordTexturePath);
            if (existing != null)
            {
                if (tex != null && existing.HasProperty("_BaseMap"))
                    existing.SetTexture("_BaseMap", tex);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.58f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.62f);

            AssetDatabase.CreateAsset(mat, SwordMatPath);
            return mat;
        }

        private static GameObject BuildDoctorGameObject(
            AnimatorController controller,
            Material swordMat,
            Vector3 worldPos,
            List<MansionPatrolRoute> routes)
        {
            var root = new GameObject("Doctor_AI");
            root.transform.position = worldPos;
            root.transform.rotation = Quaternion.identity;

            // NavMeshAgent
            var agent = root.AddComponent<NavMeshAgent>();
            agent.agentTypeID = 0;
            agent.radius = 0.34f;
            agent.height = 1.95f;
            agent.speed = 1.95f;
            agent.angularSpeed = 360f;
            agent.acceleration = 14f;
            agent.stoppingDistance = 0.3f;
            agent.autoBraking = true;

            // Body collider (so player cannot walk through the Doctor)
            var cap = root.AddComponent<CapsuleCollider>();
            cap.radius = 0.34f;
            cap.height = 1.92f;
            cap.center = new Vector3(0f, 0.96f, 0f);

            // Instantiate Doctor.glb visual model
            var docAsset = AssetDatabase.LoadAssetAtPath<GameObject>(DoctorModelPath);
            Transform headBone = null;
            Transform rightHandBone = null;
            Transform swordSocket = null;
            Animator modelAnimator = null;

            if (docAsset != null)
            {
                var modelInst = (GameObject)PrefabUtility.InstantiatePrefab(docAsset);
                modelInst.name = "DoctorModel";
                modelInst.transform.SetParent(root.transform, false);
                modelInst.transform.localPosition = Vector3.zero;
                modelInst.transform.localRotation = Quaternion.identity;

                modelAnimator = modelInst.GetComponentInChildren<Animator>();
                if (modelAnimator == null) modelAnimator = modelInst.AddComponent<Animator>();

                var avatar = AssetDatabase.LoadAssetAtPath<Avatar>(AvatarPath);
                if (avatar == null || !avatar.isValid)
                {
                    if (avatar != null) AssetDatabase.DeleteAsset(AvatarPath);
                    avatar = AvatarBuilder.BuildGenericAvatar(modelInst, "");
                    avatar.name = "Avatar_Doctor";
                    AssetDatabase.CreateAsset(avatar, AvatarPath);
                }
                modelAnimator.avatar = avatar;
                modelAnimator.runtimeAnimatorController = controller;
                modelAnimator.applyRootMotion = false;
                modelAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                headBone = FindDeepChild(modelInst.transform, "Head");
                rightHandBone = FindDeepChild(modelInst.transform, "RightHand");

                // Attach WPS1.fbx sword cleanly into Doctor's RightHand
                if (rightHandBone != null)
                {
                    var socketGo = new GameObject("SwordGripSocket");
                    swordSocket = socketGo.transform;
                    swordSocket.SetParent(rightHandBone, false);
                    // Palm center offset in RightHand local space (between wrist & curled fingers)
                    swordSocket.localPosition = new Vector3(0.005f, 0.105f, 0.022f);
                    // Angles the blade cleanly forward & slightly outward so it never clips the coat
                    swordSocket.localRotation = Quaternion.Euler(6f, -15f, -10f);

                    var swordAsset = AssetDatabase.LoadAssetAtPath<GameObject>(SwordModelPath);
                    if (swordAsset != null)
                    {
                        var swordInst = (GameObject)PrefabUtility.InstantiatePrefab(swordAsset);
                        swordInst.name = "WPS1_Sword";
                        swordInst.transform.SetParent(swordSocket, false);

                        // WPS1 raw mesh is 1.28m long along X (ribbed grip centered at ~(+0.30, +0.078, -0.060), tip at -0.815).
                        // Scale 0.86 gives a realistic ~1.10m sword length, with the ribbed grip centered in palm!
                        const float swordScale = 0.86f;
                        swordInst.transform.localScale = Vector3.one * swordScale;
                        swordInst.transform.localRotation = Quaternion.identity;
                        swordInst.transform.localPosition = new Vector3(-0.305f, -0.078f, 0.060f) * swordScale;

                        // Apply URP material & disable colliders on the sword so it doesn't snag NavMesh/player
                        foreach (var r in swordInst.GetComponentsInChildren<Renderer>())
                        {
                            if (swordMat != null) r.sharedMaterial = swordMat;
                        }
                        foreach (var c in swordInst.GetComponentsInChildren<Collider>())
                            Object.DestroyImmediate(c);
                    }
                }
            }

            // Create clean EyeOrigin transform attached to Head (pointing forward along Doctor's gaze)
            Transform eyeOrigin = null;
            if (headBone != null)
            {
                var eyeGo = new GameObject("DoctorEyeOrigin");
                eyeOrigin = eyeGo.transform;
                eyeOrigin.SetParent(headBone, false);
                eyeOrigin.localPosition = new Vector3(0f, 0.05f, 0.12f);
                eyeOrigin.localRotation = Quaternion.identity;
            }

            // Attach the 4 modular AI components
            var vision = root.AddComponent<DoctorVisionSensor>();
            vision.EyeOrigin = eyeOrigin != null ? eyeOrigin : root.transform;
            vision.ViewDistance = 12f;
            vision.FieldOfViewAngle = 100f;
            vision.DetectionTimeToChase = 1.15f;
            vision.DrawVisionGizmos = true;

            var playerObj = Object.FindAnyObjectByType<MansionTestPlayer>();
            if (playerObj != null)
                vision.TargetPlayer = playerObj.transform;

            var hearing = root.AddComponent<DoctorHearingSensor>();
            hearing.PlayerWalkRadius = 5.5f;
            hearing.PlayerRunRadius = 12.5f;
            hearing.DoorOpenRadius = 9.0f;
            hearing.DoorSlamRadius = 18.0f;
            hearing.ObjectDropRadius = 15.0f;
            hearing.PocketWatchRadius = 16.0f;

            var animDriver = root.AddComponent<DoctorAnimationDriver>();
            animDriver.ModelAnimator = modelAnimator;
            animDriver.SwordGripSocket = swordSocket;
            animDriver.AutoResolveBones();

            var ai = root.AddComponent<DoctorAIController>();
            ai.PatrolSpeed = 1.95f;
            ai.ChaseSpeed = 4.65f;
            ai.InvestigateSpeed = 2.65f;
            ai.SearchSpeed = 2.35f;
            ai.ReturnSpeed = 2.25f;
            ai.CaptureDistance = 1.35f;
            ai.AutoCycleRoutes = true;
            if (routes != null)
            {
                ai.PatrolRoutes = new List<MansionPatrolRoute>(routes);
                ai.ActiveRouteIndex = 0;
            }

            return root;
        }

        private static List<MansionPatrolRoute> BuildPatrolRoutes(Transform parent)
        {
            var result = new List<MansionPatrolRoute>();

            // Route 1: Floor 1 Main Loop (Main Hall -> North Hallway -> Grand Library -> Control Room -> Dining)
            var r1 = CreateRoute(parent, "Route1_Floor1_MainLoop", pingPong: false, new Color(0.18f, 0.88f, 1f, 0.95f), new[]
            {
                ("Main Hall Center",      new Vector3(-0.8f,  0f, -3.5f)),
                ("North Hallway Center",  new Vector3(-0.8f,  0f,  1.85f)),
                ("North Hallway East",    new Vector3( 2.2f,  0f,  1.85f)),
                ("Grand Library",         new Vector3( 6.0f,  0f,  2.6f)),
                ("North Hallway Center2", new Vector3(-0.8f,  0f,  1.85f)),
                ("Main Hall South",       new Vector3( 0.0f,  0f, -5.2f)),
                ("Control & Task Room",   new Vector3( 5.8f,  0f, -4.4f)),
                ("Main Hall West",        new Vector3(-2.1f,  0f, -3.2f)),
                ("Dining Room North",     new Vector3(-5.0f,  0f, -0.8f)),
                ("Dining Room South",     new Vector3(-4.5f,  0f, -5.4f)),
            });
            result.Add(r1);

            // Route 2: Multi-Floor Patrol (Floor 1 Main Hall -> Stairs UP -> Floor 2 Hallway & Portrait Gallery -> Stairs DOWN)
            var r2 = CreateRoute(parent, "Route2_MultiFloor_F1_F2", pingPong: true, new Color(0.98f, 0.72f, 0.18f, 0.95f), new[]
            {
                ("F1 Main Hall Base",     new Vector3( 0.4f,  0f,  -5.4f)),
                ("F1 Stair Foot",         new Vector3( 2.6f,  0f,  -5.5f)),
                ("F2 Top Landing",        new Vector3( 2.5f,  3.4f, -0.3f)),
                ("F2 Hallway Center",     new Vector3(-0.5f,  3.4f, -2.5f)),
                ("F2 Portrait Gallery",   new Vector3( 0.0f,  3.4f,  3.5f)),
                ("F2 Hallway South",      new Vector3(-1.4f,  3.4f, -5.2f)),
            });
            result.Add(r2);

            // Route 3: Floor 1 Kitchen & Storage Sweep (Ping-Pong)
            var r3 = CreateRoute(parent, "Route3_Floor1_KitchenWing", pingPong: true, new Color(0.55f, 0.98f, 0.42f, 0.95f), new[]
            {
                ("North Hallway West",    new Vector3(-2.2f,  0f,  1.85f)),
                ("Kitchen Center",        new Vector3(-6.2f,  0f,  2.8f)),
                ("Dining Room East",      new Vector3(-4.6f,  0f, -1.6f)),
                ("Main Hall North",       new Vector3(-0.8f,  0f, -1.4f)),
                ("Storage Closet Entry",  new Vector3( 1.75f, 0f,  4.8f)),
            });
            result.Add(r3);

            return result;
        }

        private static MansionPatrolRoute CreateRoute(
            Transform parent, string name, bool pingPong, Color color, (string label, Vector3 pos)[] points)
        {
            var rGo = new GameObject(name);
            rGo.transform.SetParent(parent, false);
            var route = rGo.AddComponent<MansionPatrolRoute>();
            route.RouteName = name;
            route.PingPong = pingPong;
            route.GizmoColor = color;

            for (int i = 0; i < points.Length; i++)
            {
                Vector3 pos = points[i].pos;
                if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 1.5f, NavMesh.AllAreas))
                    pos = hit.position;

                var pGo = new GameObject($"WP_{i + 1:00}_{points[i].label}");
                pGo.transform.SetParent(rGo.transform, false);
                pGo.transform.position = pos;
                var wp = pGo.AddComponent<MansionPatrolPoint>();
                wp.PointLabel = points[i].label;
                wp.WaitTimeMin = 2.0f;
                wp.WaitTimeMax = 3.0f;
                wp.LookAround = true;
                wp.LookAroundAngle = 68f;
                route.Waypoints.Add(wp);
            }

            return route;
        }

        private static void BuildHidingSpots(Transform parent)
        {
            var spots = new (string label, Vector3 pos, Vector3 standPos)[]
            {
                ("Washroom Safe Corner",     new Vector3(-2.6f, 0f,  5.9f), new Vector3(-1.75f, 0f,  4.6f)),
                ("Storage Closet Corner",    new Vector3( 2.6f, 0f,  5.9f), new Vector3( 1.75f, 0f,  4.7f)),
                ("Kitchen Pantry Corner",    new Vector3(-8.0f, 0f,  5.8f), new Vector3(-6.6f,  0f,  4.8f)),
                ("Dining Behind Table",      new Vector3(-8.0f, 0f, -3.2f), new Vector3(-7.7f,  0f, -1.3f)),
                ("Grand Library Alcove",     new Vector3( 7.6f, 0f,  5.3f), new Vector3( 6.4f,  0f,  4.2f)),
                ("Control Room Corner",      new Vector3( 8.0f, 0f, -5.8f), new Vector3( 6.6f,  0f, -4.6f)),
                ("Portrait Gallery Corner",  new Vector3(-2.4f, 3.4f, 5.8f), new Vector3(-1.4f, 3.4f, 4.5f)),
            };

            foreach (var s in spots)
            {
                var go = new GameObject($"HidingSpot_{s.label}");
                go.transform.SetParent(parent, false);
                go.transform.position = s.pos;

                var standGo = new GameObject("InspectStandPoint");
                standGo.transform.SetParent(go.transform, false);
                Vector3 stand = s.standPos;
                if (NavMesh.SamplePosition(stand, out NavMeshHit hit, 1.5f, NavMesh.AllAreas))
                    stand = hit.position;
                standGo.transform.position = stand;

                var spot = go.AddComponent<MansionHidingSpot>();
                spot.SpotLabel = s.label;
                spot.InspectStandPoint = standGo.transform;
                spot.CheckDuration = 2.4f;
                spot.RevealRadius = 1.75f;
            }
        }

        private static void ConfigureMansionDoorsForNavMesh()
        {
            var doors = Object.FindObjectsByType<MansionDoor>();
            foreach (var door in doors)
            {
                if (door == null) continue;
                var leafColliders = door.GetComponentsInChildren<Collider>(true);
                NavMeshObstacle firstObs = null;

                foreach (var col in leafColliders)
                {
                    if (col == null || col.isTrigger) continue;
                    GameObject leafGo = col.gameObject;

                    // Exclude door leaf from static NavMesh bake so unlocked doorways stay traversable
                    var mod = leafGo.GetComponent<NavMeshModifier>();
                    if (mod == null) mod = leafGo.AddComponent<NavMeshModifier>();
                    mod.ignoreFromBuild = true;

                    // Add NavMeshObstacle that ONLY carves when the door is locked or unpowered
                    var obs = leafGo.GetComponent<NavMeshObstacle>();
                    if (obs == null) obs = leafGo.AddComponent<NavMeshObstacle>();
                    obs.shape = NavMeshObstacleShape.Box;
                    obs.carving = true;
                    obs.carveOnlyStationary = true;
                    obs.size = new Vector3(1.25f, 2.25f, 0.25f);
                    obs.enabled = door.IsLocked || door.RequiresPower;

                    if (firstObs == null) firstObs = obs;
                }

                door.LockedNavObstacle = firstObs;
                EditorUtility.SetDirty(door);
            }
        }

        private static void ConfigureNavMeshAgentSettings(float radius, float height, float maxSlope, float stepHeight)
        {
            var navSettingsAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset");
            if (navSettingsAsset == null || navSettingsAsset.Length == 0) return;

            var so = new SerializedObject(navSettingsAsset[0]);
            var settingsProp = so.FindProperty("m_Settings");
            if (settingsProp != null && settingsProp.isArray && settingsProp.arraySize > 0)
            {
                var elem = settingsProp.GetArrayElementAtIndex(0);
                var pRad = elem.FindPropertyRelative("agentRadius");
                var pHeight = elem.FindPropertyRelative("agentHeight");
                var pSlope = elem.FindPropertyRelative("agentSlope");
                var pClimb = elem.FindPropertyRelative("agentClimb");

                if (pRad != null) pRad.floatValue = radius;
                if (pHeight != null) pHeight.floatValue = height;
                if (pSlope != null) pSlope.floatValue = maxSlope;
                if (pClimb != null) pClimb.floatValue = stepHeight;

                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void BuildSampleNoiseProp(Transform aiRoot)
        {
            var prop = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            prop.name = "Prop_TestNoiseObject_Emitter";
            prop.transform.SetParent(aiRoot, false);
            prop.transform.position = new Vector3(-2.6f, 0.35f, 1.85f);
            prop.transform.localScale = new Vector3(0.22f, 0.24f, 0.22f);

            var rb = prop.AddComponent<Rigidbody>();
            rb.mass = 0.8f;

            var emitter = prop.AddComponent<MansionSoundEmitter>();
            emitter.DefaultSoundType = MansionSoundType.ObjectDrop;
            emitter.EmitOnCollision = true;
            emitter.MinImpactVelocity = 1.2f;
        }

        private static Transform FindDeepChild(Transform parent, string name)
        {
            if (parent == null) return null;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform c = parent.GetChild(i);
                if (c.name == name) return c;
                Transform f = FindDeepChild(c, name);
                if (f != null) return f;
            }
            return null;
        }

        private static void EnsureDir(string assetDir)
        {
            if (AssetDatabase.IsValidFolder(assetDir)) return;
            string[] parts = assetDir.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }
    }
}
