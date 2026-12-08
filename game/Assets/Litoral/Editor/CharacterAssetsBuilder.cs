using System.Collections.Generic;
using System.Linq;
using Litoral.Client.Characters;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Litoral.Editor
{
    /// <summary>
    /// Arma el personaje provisorio a partir del arte de terceros (Quaternius, CC0):
    /// ajusta las animaciones, crea los materiales URP, el Animator Controller y el prefab.
    /// </summary>
    public static class CharacterAssetsBuilder
    {
        private const string ArtFolder = "Assets/Litoral/Art/Terceros/Quaternius";
        private const string AnimationsPath = ArtFolder + "/Animaciones/UAL1_Standard_RM.fbx";
        private const string BodyPath = ArtFolder + "/Personaje/Superhero_Male_FullBody.fbx";
        private static readonly string[] HairPaths =
        {
            ArtFolder + "/Personaje/Hair_Buzzed.fbx",
            ArtFolder + "/Personaje/Hair_Beard.fbx",
        };
        private const string TexturesFolder = ArtFolder + "/Texturas";

        private const string OutputFolder = "Assets/Litoral/Personajes";
        private const string MaterialsFolder = OutputFolder + "/Materiales";
        public const string ControllerPath = OutputFolder + "/Personaje.controller";
        public const string PrefabPath = OutputFolder + "/Personaje.prefab";

        public const string IdleClip = "Idle_Loop";
        public const string WalkClip = "Walk_Loop";
        public const string JogClip = "Jog_Fwd_Loop";
        public const string SprintClip = "Sprint_Loop";
        public const string CrouchIdleClip = "Crouch_Idle_Loop";
        public const string CrouchWalkClip = "Crouch_Fwd_Loop";
        public const string JumpStartClip = "Jump_Start";
        public const string JumpLoopClip = "Jump_Loop";
        public const string JumpLandClip = "Jump_Land";
        /// <summary>Jump_Start recortado desde el despegue (MB.3: el salto sale al instante, sin agacharse antes).</summary>
        public const string JumpTakeoffClip = "Jump_Start_Despegue";
        /// <summary>Cuánto del impulso se usa desde el despegue; después sigue la pose del aire.</summary>
        private const float TakeoffClipSeconds = 0.45f;
        // MB.3: poses durante las acciones (pocas y genéricas, como en el género).
        public const string KneelClip = "Fixing_Kneeling";
        public const string PunchClip = "Punch_Cross";
        public const string InteractClip = "Interact";

        /// <summary>Velocidades naturales medidas de las animaciones (m/s), para el driver.</summary>
        public static readonly Dictionary<string, float> NaturalSpeeds = new Dictionary<string, float>();

        public static GameObject Build()
        {
            ConfigureAnimationClips();
            Dictionary<string, AnimationClip> clips = LoadClips();
            GameObject prefab = BuildPrefab();
            MeasureNaturalSpeeds(prefab, clips);
            AnimatorController controller = BuildController(clips);

            GameObject contents = PrefabUtility.LoadPrefabContents(PrefabPath);
            contents.GetComponentInChildren<Animator>().runtimeAnimatorController = controller;
            LocomotionClipSpeeds speeds = contents.GetComponentInChildren<LocomotionClipSpeeds>();
            speeds.Walk = NaturalSpeeds[WalkClip];
            speeds.Jog = NaturalSpeeds[JogClip];
            speeds.Sprint = NaturalSpeeds[SprintClip];
            speeds.Crouch = NaturalSpeeds[CrouchWalkClip];
            PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
            PrefabUtility.UnloadPrefabContents(contents);
            return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        }

        private static void ConfigureAnimationClips()
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(AnimationsPath);
            if (importer == null) throw new System.InvalidOperationException("[Litoral] Falta " + AnimationsPath);

            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            foreach (ModelImporterClipAnimation clip in clips)
            {
                // "Armature|Idle_Loop" → "Idle_Loop"
                clip.name = clip.name.Substring(clip.name.LastIndexOf('|') + 1);
                clip.loopTime = clip.name.EndsWith("_Loop") || clip.name == KneelClip || clip.name == InteractClip;
                // Giro y altura quedan en la pose; el avance (XZ) se extrae como movimiento de raíz,
                // que no se aplica: el personaje lo mueve la simulación.
                clip.lockRootRotation = true;
                clip.keepOriginalOrientation = true;
                clip.lockRootHeightY = true;
                clip.keepOriginalPositionY = true;
                clip.lockRootPositionXZ = false;
                clip.keepOriginalPositionXZ = true;
            }
            importer.clipAnimations = clips;
            importer.SaveAndReimport();

            // Recorte del impulso del salto: desde que la cadera vuelve a la altura de parado después de agacharse.
            AnimationClip start = AssetDatabase.LoadAllAssetsAtPath(AnimationsPath).OfType<AnimationClip>().First(c => c.name == JumpStartClip);
            float takeoff = TakeoffTime(start);
            ModelImporterClipAnimation source = clips.First(c => c.name == JumpStartClip);
            float rate = importer.importedTakeInfos.First(t => t.name.EndsWith(JumpStartClip)).sampleRate;
            var trimmed = new ModelImporterClipAnimation
            {
                takeName = source.takeName,
                name = JumpTakeoffClip,
                firstFrame = source.firstFrame + takeoff * rate,
                lastFrame = Mathf.Min(source.lastFrame, source.firstFrame + (takeoff + TakeoffClipSeconds) * rate),
                loopTime = false,
                lockRootRotation = true, keepOriginalOrientation = true,
                lockRootHeightY = true, keepOriginalPositionY = true,
                lockRootPositionXZ = false, keepOriginalPositionXZ = true,
            };
            importer.clipAnimations = clips.Append(trimmed).ToArray();
            importer.SaveAndReimport();
            Debug.Log($"[Litoral] Salto: {JumpStartClip} dura {start.length:0.00} s; despega a los {takeoff:0.00} s y se usa desde ahí ({JumpTakeoffClip}, {Mathf.Min(start.length - takeoff, TakeoffClipSeconds):0.00} s)");
        }

        /// <summary>
        /// Segundo del despegue: el clip arranca agachado y se estira; el despegue es cuando la cadera llega al 90 % de
        /// la extensión. Lo de antes (agacharse para tomar impulso) no va: en el juego el salto sale al instante.
        /// </summary>
        private static float TakeoffTime(AnimationClip clip)
        {
            EditorCurveBinding binding = AnimationUtility.GetCurveBindings(clip).FirstOrDefault(b => b.propertyName == "RootT.y");
            AnimationCurve curve = binding.propertyName == null ? null : AnimationUtility.GetEditorCurve(clip, binding);
            if (curve == null)
            {
                Debug.LogWarning("[Litoral] Salto: no encontré la curva de la cadera; se usa el clip entero");
                return 0f;
            }
            const float step = 1f / 120f;
            float lowest = float.MaxValue, lowestAt = 0f, highest = float.MinValue;
            for (float t = 0f; t <= clip.length; t += step)
            {
                float y = curve.Evaluate(t);
                if (y < lowest) { lowest = y; lowestAt = t; }
            }
            for (float t = lowestAt; t <= clip.length; t += step) highest = Mathf.Max(highest, curve.Evaluate(t));
            float threshold = lowest + 0.9f * (highest - lowest);
            for (float t = lowestAt; t <= clip.length; t += step)
            {
                if (curve.Evaluate(t) >= threshold) return t;
            }
            return lowestAt;
        }

        private static Dictionary<string, AnimationClip> LoadClips()
        {
            var clips = AssetDatabase.LoadAllAssetsAtPath(AnimationsPath)
                .OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__"))
                .ToDictionary(c => c.name);
            foreach (string name in new[] { IdleClip, WalkClip, JogClip, SprintClip, CrouchIdleClip, CrouchWalkClip,
                         JumpStartClip, JumpTakeoffClip, JumpLoopClip, JumpLandClip, KneelClip, PunchClip, InteractClip })
            {
                if (!clips.ContainsKey(name))
                {
                    throw new System.InvalidOperationException(
                        $"[Litoral] Falta la animación {name}. Hay: {string.Join(", ", clips.Keys)}");
                }
            }
            return clips;
        }

        private static AnimatorController BuildController(Dictionary<string, AnimationClip> clips)
        {
            EditorFolders.Ensure(OutputFolder);
            AssetDatabase.DeleteAsset(ControllerPath);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Velocidad", AnimatorControllerParameterType.Float);
            controller.AddParameter("Ritmo", AnimatorControllerParameterType.Float);
            controller.parameters = controller.parameters.Select(p =>
            {
                if (p.name == "Ritmo") p.defaultFloat = 1f;
                return p;
            }).ToArray();
            controller.AddParameter("Agachado", AnimatorControllerParameterType.Bool);
            controller.AddParameter("EnElAire", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Saltar", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine machine = controller.layers[0].stateMachine;

            AnimatorState locomotion = AddBlendState(controller, machine, "Locomocion", new Vector3(300, 0),
                (clips[IdleClip], 0f), (clips[WalkClip], NaturalSpeeds[WalkClip]), (clips[JogClip], NaturalSpeeds[JogClip]),
                (clips[SprintClip], NaturalSpeeds[SprintClip]));
            AnimatorState crouch = AddBlendState(controller, machine, "Agachado", new Vector3(300, 120),
                (clips[CrouchIdleClip], 0f), (clips[CrouchWalkClip], NaturalSpeeds[CrouchWalkClip]));
            AnimatorState jumpStart = AddState(machine, "Salto", clips[JumpTakeoffClip], new Vector3(600, -80));
            AnimatorState air = AddState(machine, "Aire", clips[JumpLoopClip], new Vector3(600, 40));
            AnimatorState land = AddState(machine, "Aterrizaje", clips[JumpLandClip], new Vector3(600, 160));
            machine.defaultState = locomotion;

            Transition(locomotion, crouch, 0.2f).AddCondition(AnimatorConditionMode.If, 0, "Agachado");
            Transition(crouch, locomotion, 0.2f).AddCondition(AnimatorConditionMode.IfNot, 0, "Agachado");

            AnimatorStateTransition jump = machine.AddAnyStateTransition(jumpStart);
            jump.duration = 0.08f;
            jump.canTransitionToSelf = false;
            jump.AddCondition(AnimatorConditionMode.If, 0, "Saltar");

            AnimatorStateTransition startToAir = Transition(jumpStart, air, 0.1f);
            startToAir.hasExitTime = true;
            startToAir.exitTime = 0.8f;
            Transition(jumpStart, land, 0.08f).AddCondition(AnimatorConditionMode.IfNot, 0, "EnElAire");

            Transition(locomotion, air, 0.15f).AddCondition(AnimatorConditionMode.If, 0, "EnElAire");
            Transition(crouch, air, 0.15f).AddCondition(AnimatorConditionMode.If, 0, "EnElAire");
            Transition(air, land, 0.05f).AddCondition(AnimatorConditionMode.IfNot, 0, "EnElAire");

            // MB.3: la hundida al caer dura lo que dicen los datos (LandingSeconds), también corriendo.
            float landingSeconds = MovementDataBuilder.GetOrCreate().LandingSeconds;
            AnimationClip landClip = clips[JumpLandClip];
            float landExit = landingSeconds > 0f ? Mathf.Clamp(landingSeconds / landClip.length, 0.05f, 0.95f) : 0.6f;
            AnimatorStateTransition landDone = Transition(land, locomotion, 0.12f);
            landDone.hasExitTime = true;
            landDone.exitTime = landExit;
            Debug.Log($"[Litoral] Aterrizaje: {JumpLandClip} dura {landClip.length:0.00} s; vuelve a correr a los {landExit * landClip.length:0.00} s");
            Transition(land, crouch, 0.15f).AddCondition(AnimatorConditionMode.If, 0, "Agachado");

            AddActionPoses(controller, machine, locomotion, clips);
            AddHandsUpLayer(controller);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        /// <summary>
        /// Poses durante las acciones (parámetro entero "Accion", ver <see cref="Litoral.Client.Characters.ActionPose"/>):
        /// 1 en cuclillas, 2 arrodillado, 3 golpe, 4 manipular con las manos adelante. 0 vuelve a moverse.
        /// </summary>
        private static void AddActionPoses(AnimatorController controller, AnimatorStateMachine machine, AnimatorState locomotion,
            Dictionary<string, AnimationClip> clips)
        {
            controller.AddParameter(Litoral.Client.Characters.ActionPose.Parameter, AnimatorControllerParameterType.Int);
            (int pose, string name, string clip)[] poses =
            {
                ((int)Litoral.Client.Characters.ActionPoseKind.Squat, "Cuclillas", CrouchIdleClip),
                ((int)Litoral.Client.Characters.ActionPoseKind.Kneel, "Arrodillado", KneelClip),
                ((int)Litoral.Client.Characters.ActionPoseKind.Strike, "Golpe", PunchClip),
                ((int)Litoral.Client.Characters.ActionPoseKind.Handle, "Manipular", InteractClip),
            };
            for (int i = 0; i < poses.Length; i++)
            {
                AnimatorState state = AddState(machine, poses[i].name, clips[poses[i].clip], new Vector3(0, 260 + i * 70));
                AnimatorStateTransition enter = machine.AddAnyStateTransition(state);
                enter.duration = 0.15f;
                enter.canTransitionToSelf = false;
                enter.AddCondition(AnimatorConditionMode.Equals, poses[i].pose, Litoral.Client.Characters.ActionPose.Parameter);
                Transition(state, locomotion, 0.2f).AddCondition(AnimatorConditionMode.NotEqual, poses[i].pose, Litoral.Client.Characters.ActionPose.Parameter);
            }
        }

        public const string HandsUpLayer = "Brazos";
        private const string HandsUpClipPath = OutputFolder + "/ManosArriba.anim";
        private const string ArmsMaskPath = OutputFolder + "/SoloBrazos.mask";

        /// <summary>
        /// Capa "Brazos" (solo brazos y manos) con la pose de manos arriba. Su peso lo maneja
        /// <see cref="Litoral.Client.Characters.HandsUpPose"/>: 0 = brazos de la locomoción, 1 = manos arriba.
        /// La pose se arma con músculos del esqueleto humanoide (no hay una animación así en el paquete).
        /// </summary>
        private static void AddHandsUpLayer(AnimatorController controller)
        {
            var clip = new AnimationClip { name = "ManosArriba" };
            var muscles = new Dictionary<string, float>
            {
                ["Shoulder Down-Up"] = 0.35f,
                ["Arm Down-Up"] = 0.6f,
                ["Arm Front-Back"] = 0.05f,
                ["Arm Twist In-Out"] = 0.8f,
                ["Forearm Stretch"] = -0.15f,
                ["Forearm Twist In-Out"] = 0f,
                ["Hand Down-Up"] = 0f,
                ["Hand In-Out"] = 0f,
            };
            foreach (string side in new[] { "Left", "Right" })
            {
                foreach (KeyValuePair<string, float> muscle in muscles)
                {
                    var binding = EditorCurveBinding.FloatCurve("", typeof(Animator), $"{side} {muscle.Key}");
                    AnimationUtility.SetEditorCurve(clip, binding, AnimationCurve.Constant(0f, 1f, muscle.Value));
                }
            }
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.DeleteAsset(HandsUpClipPath);
            AssetDatabase.CreateAsset(clip, HandsUpClipPath);

            var mask = new AvatarMask();
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
            {
                var part = (AvatarMaskBodyPart)i;
                bool arm = part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.RightArm
                    || part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers;
                mask.SetHumanoidBodyPartActive(part, arm);
            }
            AssetDatabase.DeleteAsset(ArmsMaskPath);
            AssetDatabase.CreateAsset(mask, ArmsMaskPath);

            var layer = new AnimatorControllerLayer
            {
                name = HandsUpLayer,
                defaultWeight = 0f,
                avatarMask = mask,
                blendingMode = AnimatorLayerBlendingMode.Override,
                stateMachine = new AnimatorStateMachine { name = HandsUpLayer, hideFlags = HideFlags.HideInHierarchy },
            };
            AssetDatabase.AddObjectToAsset(layer.stateMachine, controller);
            AnimatorState pose = layer.stateMachine.AddState("ManosArriba", new Vector3(300, 0));
            pose.motion = clip;
            layer.stateMachine.defaultState = pose;
            controller.AddLayer(layer);
        }

        private static AnimatorState AddBlendState(AnimatorController controller, AnimatorStateMachine machine,
            string name, Vector3 position, params (AnimationClip clip, float threshold)[] motions)
        {
            AnimatorState state = machine.AddState(name, position);
            var tree = new BlendTree
            {
                name = name,
                blendType = BlendTreeType.Simple1D,
                blendParameter = "Velocidad",
                useAutomaticThresholds = false,
                hideFlags = HideFlags.HideInHierarchy,
            };
            AssetDatabase.AddObjectToAsset(tree, controller);
            foreach ((AnimationClip clip, float threshold) in motions) tree.AddChild(clip, threshold);
            state.motion = tree;
            state.speedParameter = "Ritmo";
            state.speedParameterActive = true;
            return state;
        }

        private static AnimatorState AddState(AnimatorStateMachine machine, string name, Motion motion, Vector3 position)
        {
            AnimatorState state = machine.AddState(name, position);
            state.motion = motion;
            return state;
        }

        private static AnimatorStateTransition Transition(AnimatorState from, AnimatorState to, float duration)
        {
            AnimatorStateTransition transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = duration;
            return transition;
        }

        private static GameObject BuildPrefab()
        {
            // H1.2: si está el personaje propio (tools/modelar.ps1 -Que personaje) se usa ese;
            // si no, el provisorio de Quaternius.
            bool own = System.IO.File.Exists(OwnArtImporter.CharacterModelPath);
            string modelPath = own ? OwnArtImporter.PrepareCharacter() : BodyPath;

            var bodyModel = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            var root = new GameObject("Personaje");
            var body = (GameObject)PrefabUtility.InstantiatePrefab(bodyModel);
            PrefabUtility.UnpackPrefabInstance(body, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            body.name = "Modelo";
            body.transform.SetParent(root.transform, false);
            Dictionary<string, Transform> bones = body.GetComponentsInChildren<Transform>()
                .GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());

            // Las animaciones (humanoides) conservan la orientación con que se grabaron, mirando hacia -Z;
            // en Litoral "adelante" es +Z. Vale para cualquier modelo que las use.
            body.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            if (!own)
            {
                Dictionary<string, Material> materials = BuildMaterials();
                foreach (string hairPath in HairPaths) AttachSkinnedPart(hairPath, body.transform, bones);
                foreach (Renderer renderer in body.GetComponentsInChildren<Renderer>())
                {
                    renderer.sharedMaterials = renderer.sharedMaterials.Select(m => PickMaterial(m, materials)).ToArray();
                }
            }
            foreach (SkinnedMeshRenderer skinned in body.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                skinned.updateWhenOffscreen = true;
                // El pasamontañas arranca guardado: lo muestra BalaclavaView cuando el personaje se lo pone.
                if (skinned.name == Litoral.Client.Roles.BalaclavaView.MaskPart) skinned.enabled = false;
            }

            Animator animator = body.GetComponent<Animator>() ?? body.AddComponent<Animator>();
            animator.avatar = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Avatar>().First();
            animator.applyRootMotion = false;
            body.AddComponent<LocomotionClipSpeeds>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            Bounds bounds = new Bounds(root.transform.position, Vector3.zero);
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(renderer.bounds);
            Debug.Log($"[Litoral] Personaje: alto {bounds.size.y:0.00} m, avatar humanoide válido: {animator.avatar.isHuman && animator.avatar.isValid}");

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>Agrega una pieza con huesos (pelo, barba) y la engancha al esqueleto del personaje.</summary>
        private static void AttachSkinnedPart(string path, Transform body, Dictionary<string, Transform> bones)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (SkinnedMeshRenderer part in instance.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                part.bones = part.bones.Select(b => b != null && bones.TryGetValue(b.name, out Transform t) ? t : null).ToArray();
                if (part.rootBone != null && bones.TryGetValue(part.rootBone.name, out Transform root)) part.rootBone = root;
                part.transform.SetParent(body, false);
                part.name = model.name;
            }
            Object.DestroyImmediate(instance);
        }

        private static Material PickMaterial(Material imported, Dictionary<string, Material> materials)
        {
            string name = imported != null ? imported.name : string.Empty;
            if (name.Contains("Hair")) return materials["Pelo"];
            if (name.Contains("Eye")) return materials["Ojos"];
            return materials["Cuerpo"];
        }

        private static Dictionary<string, Material> BuildMaterials()
        {
            EditorFolders.Ensure(MaterialsFolder);
            return new Dictionary<string, Material>
            {
                ["Cuerpo"] = LitMaterial("Cuerpo", "T_Superhero_Male_Dark", "T_Superhero_Male_Normal", 0.35f, false),
                ["Pelo"] = LitMaterial("Pelo", "T_Hair_1_BaseColor", "T_Hair_1_Normal", 0.25f, true,
                    new Color(0.2f, 0.13f, 0.08f)),
                ["Ojos"] = LitMaterial("Ojos", "T_Eye_Brown", "T_Eye_Normal", 0.8f, false),
            };
        }

        private static Material LitMaterial(string name, string baseMap, string normalMap, float smoothness, bool cutout,
            Color? tint = null)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesFolder}/{baseMap}.png"));
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesFolder}/{normalMap}.png"));
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_Smoothness", smoothness);
            material.SetColor("_BaseColor", tint ?? Color.white);
            if (cutout)
            {
                material.SetFloat("_AlphaClip", 1f);
                material.SetFloat("_Cutoff", 0.4f);
                material.SetFloat("_Cull", 0f);
                material.EnableKeyword("_ALPHATEST_ON");
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// Mide cuántos metros por segundo avanza el personaje en cada animación de desplazamiento,
        /// reproduciéndolas con movimiento de raíz sobre el modelo real.
        /// </summary>
        private static void MeasureNaturalSpeeds(GameObject prefab, Dictionary<string, AnimationClip> clips)
        {
            NaturalSpeeds.Clear();
            foreach (string name in new[] { WalkClip, JogClip, SprintClip, CrouchWalkClip })
            {
                NaturalSpeeds[name] = MeasureSpeed(prefab, clips[name]);
                Debug.Log($"[Litoral] Velocidad natural de {name}: {NaturalSpeeds[name]:0.00} m/s");
            }
        }

        private static float MeasureSpeed(GameObject prefab, AnimationClip clip)
        {
            var instance = (GameObject)Object.Instantiate(prefab);
            try
            {
                Animator animator = instance.GetComponentInChildren<Animator>();
                var controller = new AnimatorController();
                controller.AddLayer("Medicion");
                controller.layers[0].stateMachine.AddState("Clip").motion = clip;
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = true;
                animator.Rebind();

                const float step = 1f / 60f;
                float seconds = Mathf.Max(clip.length * 2f, 1f);
                animator.Update(0f);
                Vector3 start = animator.transform.position;
                for (float t = 0f; t < seconds; t += step) animator.Update(step);
                Vector3 moved = animator.transform.position - start;
                moved.y = 0f;
                float speed = moved.magnitude / seconds;
                Debug.Log($"[Litoral]   {clip.name}: medido {speed:0.00} m/s, promedio del clip {clip.averageSpeed.magnitude:0.00} x escala {animator.humanScale:0.00}, largo {clip.length:0.00} s");
                if (speed < 0.05f)
                {
                    // Si no se pudo medir, usar el promedio que trae el clip.
                    speed = new Vector3(clip.averageSpeed.x, 0f, clip.averageSpeed.z).magnitude * animator.humanScale;
                }
                return speed;
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }
    }
}
