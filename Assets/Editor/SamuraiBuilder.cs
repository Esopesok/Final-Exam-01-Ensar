using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public static class SamuraiBuilder
{
    const string Chars = "Assets/Art/Characters/";
    const string Anim = "Assets/Animations/";
    const string Pre = "Assets/Prefabs/";
    const int Ground = 6, Player = 7, Enemy = 8, EnemyAttackLayer = 9, Platform = 10, PlayerAttack = 11;

    static Vector2 V(float x, float y) { return new Vector2(x, y); }
    static Color C(int r, int g, int b, float a = 1) { return new Color(r / 255f, g / 255f, b / 255f, a); }
    static T Load<T>(string p) where T : UnityEngine.Object
    {
        var o = AssetDatabase.LoadAssetAtPath<T>(Custom(p));
        if (o == null) throw new Exception("Missing asset: " + p);
        return o;
    }
    static string Custom(string path)
    {
        if (!path.StartsWith("Assets/Art/") && !path.StartsWith("Assets/Audio/")) return path;
        string folder = Path.GetDirectoryName("Assets/Custom/" + path.Substring("Assets/".Length)).Replace('\\', '/');
        if (!Directory.Exists(folder)) return path;
        string name = Path.GetFileNameWithoutExtension(path);
        string[] types = path.StartsWith("Assets/Audio/") ? new[] { ".wav", ".mp3", ".ogg" } : new[] { ".png", ".jpg" };
        foreach (string file in Directory.GetFiles(folder))
            if (types.Contains(Path.GetExtension(file).ToLower()) && Path.GetFileNameWithoutExtension(file).Split('@')[0] == name) return file.Replace('\\', '/');
        return path;
    }

    [MenuItem("Samurai Boss/1. Generate Art")] static void MenuArt() { SamuraiArt.Characters(); SamuraiArt.Environment(); AssetDatabase.Refresh(); Debug.Log("Samurai Boss: art generated."); }
    [MenuItem("Samurai Boss/2. Generate Audio")] static void MenuAudio() { SamuraiAudio.All(); AssetDatabase.Refresh(); Debug.Log("Samurai Boss: audio generated."); }
    [MenuItem("Samurai Boss/3. Rebuild Prefabs and Scene")]
    static void MenuBuild()
    {
        if (EditorUtility.DisplayDialog("Samurai Boss", "Animators, prefabs and BossFight.unity will be built again. Manual changes to them will be lost.", "Rebuild", "Cancel"))
            Debug.Log("Samurai Boss: " + BuildAll());
    }
    [MenuItem("Samurai Boss/3. Rebuild Prefabs and Scene", true)] static bool CanBuild() { return !Application.isPlaying; }

    public static string BuildAll() { return Import() + ", " + Animations() + ", " + Prefabs() + ", " + Scene(); }

    static AudioClip Clip(string n) { return Load<AudioClip>("Assets/Audio/" + n + ".wav"); }
    static AudioClip Song(string n) { return Load<AudioClip>("Assets/Audio/" + n + ".mp3"); }
    static void Folder(string p) { Directory.CreateDirectory(p); AssetDatabase.Refresh(); }

    static void Set(UnityEngine.Object target, params object[] pairs)
    {
        var so = new SerializedObject(target);
        for (int i = 0; i < pairs.Length; i += 2)
        {
            var p = so.FindProperty((string)pairs[i]);
            if (p == null) throw new Exception(target.GetType().Name + " has no field " + pairs[i]);
            object v = pairs[i + 1];
            if (v is Component part && p.type == "PPtr<$GameObject>") v = part.gameObject;
            if (v is UnityEngine.Object o) p.objectReferenceValue = o;
            else if (v is float f) p.floatValue = f;
            else if (v is int n) p.intValue = n;
            else if (v is Vector2 v2) p.vector2Value = v2;
            else if (v is bool b) p.boolValue = b;
            else if (v is Color c) p.colorValue = c;
            else throw new Exception("Unsupported value for " + pairs[i]);
            if (v is UnityEngine.Object && p.objectReferenceValue == null) throw new Exception("Wrong reference type for " + pairs[i]);
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    public static string Import()
    {
        AssetDatabase.Refresh();
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art", "Assets/Custom" }.Where(Directory.Exists).ToArray()))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) continue;
            ti.textureType = TextureImporterType.Sprite;
            ti.spritePixelsPerUnit = 32;
            ti.filterMode = path.Contains("SoftCircle") ? FilterMode.Bilinear : FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.maxTextureSize = 4096;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;

            bool custom = path.StartsWith("Assets/Custom/");
            string original = !custom ? path : "Assets/" + Path.ChangeExtension(path.Substring("Assets/Custom/".Length).Split('@')[0], ".png");
            if (custom && File.Exists(original))
            {
                ti.GetSourceTextureWidthAndHeight(out int _, out int newHeight);
                var old = new Texture2D(2, 2); old.LoadImage(File.ReadAllBytes(original));
                ti.spritePixelsPerUnit = 32f * newHeight / old.height;
                UnityEngine.Object.DestroyImmediate(old);
            }
            bool sheet = path.Contains("/Characters/");
            ti.spriteImportMode = sheet ? SpriteImportMode.Multiple : SpriteImportMode.Single;
            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteGenerateFallbackPhysicsShape = false;
            if (!sheet)
            {
                s.spriteAlignment = (int)SpriteAlignment.Custom;
                s.spritePivot = path.Contains("Background_Sky") ? V(0.5f, 0.5f) : path.Contains("/Background/") ? V(0.5f, 0f)
                    : path.EndsWith("Ground.png") ? V(0.5f, 119f / 128f) : path.EndsWith("Platform.png") ? V(0.5f, 101f / 108f)
                    : path.Contains("Thorn") ? V(54f / 72, 0.5f) : path.Contains("Seed") ? V(40f / 64, 0.5f) : V(0.5f, 0.5f);
                if (path.EndsWith("BarFrame.png")) s.spriteBorder = new Vector4(10, 6, 10, 6);
                if (path.EndsWith("Panel.png")) s.spriteBorder = new Vector4(14, 14, 14, 14);
            }
            ti.SetTextureSettings(s);
            ti.SaveAndReimport();
            if (sheet) Slice(path);
        }

        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio", "Assets/Custom" }.Where(Directory.Exists).ToArray()))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var ai = (AudioImporter)AssetImporter.GetAtPath(path);
            var st = ai.defaultSampleSettings;
            bool music = !path.Contains("Sfx_");
            st.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            st.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            st.quality = 0.8f;
            ai.defaultSampleSettings = st;
            ai.SaveAndReimport();
        }

        var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tags.FindProperty("layers");
        string[] names = { "Ground", "Player", "Enemy", "EnemyAttack", "Platform", "PlayerAttack" };
        for (int i = 0; i < names.Length; i++) layers.GetArrayElementAtIndex(Ground + i).stringValue = names[i];
        var tagList = tags.FindProperty("tags");
        string[] tagNames = { "Ground", "Boss", "Minion" };
        tagList.arraySize = tagNames.Length;
        for (int i = 0; i < tagNames.Length; i++) tagList.GetArrayElementAtIndex(i).stringValue = tagNames[i];
        tags.ApplyModifiedPropertiesWithoutUndo();

        var time = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TimeManager.asset")[0]);
        var step = time.FindProperty("Fixed Timestep");
        if (step.propertyType == SerializedPropertyType.Float) step.floatValue = 0.01f;
        else { var ticks = step.FindPropertyRelative("m_Count"); ticks.longValue = ticks.longValue > 0 ? (long)(0.01 * step.FindPropertyRelative("m_Rate.m_Numerator").longValue / step.FindPropertyRelative("m_Rate.m_Denominator").longValue) : 1; }
        time.ApplyModifiedPropertiesWithoutUndo();

        Physics2D.IgnoreLayerCollision(Player, Enemy, true);
        Physics2D.IgnoreLayerCollision(Enemy, Enemy, true);
        Physics2D.IgnoreLayerCollision(Enemy, EnemyAttackLayer, true);
        Physics2D.IgnoreLayerCollision(EnemyAttackLayer, EnemyAttackLayer, true);
        Physics2D.IgnoreLayerCollision(Enemy, Platform, true);
        foreach (int other in new[] { Player, EnemyAttackLayer, Platform, PlayerAttack }) Physics2D.IgnoreLayerCollision(PlayerAttack, other, true);
        EditorUtility.SetDirty(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/Physics2DSettings.asset")[0]);

        if (!File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset"))
#pragma warning disable 618
            AssetDatabase.ImportPackage("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage", false);
#pragma warning restore 618
        AssetDatabase.SaveAssets();
        return "import ok";
    }

    static void Slice(string path)
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.GetSourceTextureWidthAndHeight(out int tw, out int th);
        int w; Vector2 pivot;
        if (path.Contains("/Player/")) { w = SamuraiArt.PW; pivot = V(0.5f, 8f / SamuraiArt.PH); }
        else if (path.Contains("/Boss/")) { w = SamuraiArt.BW; pivot = V(0.5f, 8f / SamuraiArt.BH); }
        else { w = SamuraiArt.MW; pivot = V(0.5f, 8f / SamuraiArt.MH); }
        if (path.StartsWith("Assets/Custom/"))
        {
            string file = Path.GetFileNameWithoutExtension(path);
            int count = file.Contains("@") && int.TryParse(file.Split('@')[1], out int n) ? Mathf.Max(1, n) : 1;
            w = tw / count;
        }

        var fac = new SpriteDataProviderFactories();
        fac.Init();
        var dp = fac.GetSpriteEditorDataProviderFromObject(ti);
        dp.InitSpriteEditorDataProvider();
        var old = dp.GetSpriteRects().ToDictionary(r => r.name, r => r.spriteID);
        string name = Path.GetFileNameWithoutExtension(path);
        var rects = new List<SpriteRect>();
        for (int i = 0; i < tw / w; i++)
        {
            string id0 = name + "_" + i;
            rects.Add(new SpriteRect { name = id0, spriteID = old.TryGetValue(id0, out GUID id) ? id : GUID.Generate(), rect = new Rect(i * w, 0, w, th), alignment = SpriteAlignment.Custom, pivot = pivot });
        }
        dp.SetSpriteRects(rects.ToArray());
        dp.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        dp.Apply();
        ti.SaveAndReimport();
    }

    static Sprite[] Frames(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(Custom(path)).OfType<Sprite>().OrderBy(s => int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1))).ToArray();
    }

    static AnimationClip MakeClip(string who, string name, float fps, bool loop)
    {
        Sprite[] fr = Frames(Chars + who + "/" + who + "_" + name + ".png");
        if (fr.Length == 0) throw new Exception("No frames: " + who + " " + name);
        string path = Anim + who + "/" + who + "_" + name + ".anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, path); }
        clip.frameRate = fps;
        var keys = new ObjectReferenceKeyframe[fr.Length];
        for (int i = 0; i < fr.Length; i++) keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = fr[i] };
        AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
        var st = AnimationUtility.GetAnimationClipSettings(clip);
        st.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, st);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    static AnimatorController NewController(string path)
    {
        AssetDatabase.DeleteAsset(path);
        return AnimatorController.CreateAnimatorControllerAtPath(path);
    }

    static AnimatorStateTransition Setup(AnimatorStateTransition t, bool exit)
    {
        t.hasExitTime = exit; t.exitTime = 1f; t.duration = 0f; t.hasFixedDuration = true;
        t.canTransitionToSelf = false;
        return t;
    }
    static AnimatorStateTransition Go(AnimatorState a, AnimatorState b, bool exit = false) { return Setup(a.AddTransition(b), exit); }
    static AnimatorStateTransition Any(AnimatorStateMachine m, AnimatorState b) { return Setup(m.AddAnyStateTransition(b), false); }
    static AnimatorStateTransition If(this AnimatorStateTransition t, string p, bool v = true) { t.AddCondition(v ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0, p); return t; }
    static AnimatorStateTransition More(this AnimatorStateTransition t, string p, float v) { t.AddCondition(AnimatorConditionMode.Greater, v, p); return t; }
    static AnimatorStateTransition Less(this AnimatorStateTransition t, string p, float v) { t.AddCondition(AnimatorConditionMode.Less, v, p); return t; }

    static AnimatorStateTransition Is(this AnimatorStateTransition t, string p, int v) { t.AddCondition(AnimatorConditionMode.Equals, v, p); return t; }

    static AnimatorState St(AnimatorStateMachine m, string n, AnimationClip c, float x, float y)
    {
        var s = m.AddState(n, new Vector3(x, y));
        s.motion = c;
        s.writeDefaultValues = true;
        return s;
    }

    static AnimatorController Params(string path, string bools, string triggers)
    {
        var ac = NewController(path);
        foreach (string b in bools.Split(',')) ac.AddParameter(b, AnimatorControllerParameterType.Bool);
        foreach (string t in triggers.Split(',')) ac.AddParameter(t, AnimatorControllerParameterType.Trigger);
        return ac;
    }

    public static string Animations()
    {
        foreach (string f in new[] { "Player", "Boss", "Minion" }) Folder(Anim + f);

        var ac = NewController(Anim + "Player/Player.controller");
        ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ac.AddParameter("VelocityY", AnimatorControllerParameterType.Float);
        ac.AddParameter(new AnimatorControllerParameter { name = "Grounded", type = AnimatorControllerParameterType.Bool, defaultBool = true });
        ac.AddParameter("Block", AnimatorControllerParameterType.Bool);
        ac.AddParameter("Combo", AnimatorControllerParameterType.Int);
        ac.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Dash", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Dead", AnimatorControllerParameterType.Bool);
        var m = ac.layers[0].stateMachine;
        m.entryPosition = new Vector3(-280, 0); m.anyStatePosition = new Vector3(-280, 360); m.exitPosition = new Vector3(-280, -100);
        var idle = St(m, "Idle", MakeClip("Player", "Idle", 10, true), 0, 0);
        var run = St(m, "Run", MakeClip("Player", "Run", 15, true), 320, 0);
        var jump = St(m, "Jump", MakeClip("Player", "Jump", 8, true), 320, 120);
        var fall = St(m, "Fall", MakeClip("Player", "Fall", 8, true), 0, 120);
        var block = St(m, "Block", MakeClip("Player", "Block", 16, false), 0, -120);
        var atk1 = St(m, "Attack 1", MakeClip("Player", "Attack1", 20, false), 60, 220);
        var atk2 = St(m, "Attack 2", MakeClip("Player", "Attack2", 20, false), 60, 290);
        var atk3 = St(m, "Attack 3", MakeClip("Player", "Attack3", 16, false), 60, 360);
        var dash = St(m, "Dash", MakeClip("Player", "Dash", 20, false), 60, 430);
        var hurt = St(m, "Hurt", MakeClip("Player", "Hurt", 10, false), 60, 500);
        var dead = St(m, "Dead", MakeClip("Player", "Dead", 8, false), 60, 570);
        m.defaultState = idle;
        Go(idle, run).More("Speed", 0.1f); Go(run, idle).Less("Speed", 0.1f);
        foreach (var s in new[] { idle, run })
        {
            Go(s, jump).If("Grounded", false).More("VelocityY", 0.1f);
            Go(s, fall).If("Grounded", false).Less("VelocityY", 0.1f);
            Go(s, block).If("Block");
        }
        Go(block, idle).If("Block", false);
        Go(jump, fall).Less("VelocityY", 0f);
        Go(jump, idle).If("Grounded"); Go(fall, idle).If("Grounded");
        Go(fall, jump).If("Grounded", false).More("VelocityY", 0.1f);
        Any(m, dead).If("Dead");
        Any(m, hurt).If("Hurt").If("Dead", false);
        Any(m, dash).If("Dash").If("Dead", false);
        var cuts = new[] { atk1, atk2, atk3 };
        for (int i = 0; i < cuts.Length; i++)
        {
            Any(m, cuts[i]).If("Attack").Is("Combo", i).If("Dead", false);
            Go(cuts[i], block).If("Block");
        }
        foreach (var s in new[] { atk1, atk2, atk3, dash, hurt })
        {
            Go(s, fall, true).If("Grounded", false);
            Go(s, idle, true).If("Grounded");
        }

        ac = Params(Anim + "Boss/Boss.controller", "Moving,Stunned,Dead", "Attack,Slash,Lunge,Summon,Hurt,Enrage");
        m = ac.layers[0].stateMachine;
        m.entryPosition = new Vector3(-280, 0); m.anyStatePosition = new Vector3(-280, 300); m.exitPosition = new Vector3(-280, -100);
        idle = St(m, "Idle", MakeClip("Boss", "Idle", 8, true), 0, 0);
        var move = St(m, "Move", MakeClip("Boss", "Move", 9, true), 320, 0);
        var atk = St(m, "Attack (Seeds)", MakeClip("Boss", "Attack", 10, false), 60, 90);
        var slash = St(m, "Slash (Claw Sweep)", MakeClip("Boss", "Slash", 10, false), 60, 160);
        var lunge = St(m, "Lunge", MakeClip("Boss", "Lunge", 9.6f, false), 60, 230);
        var summon = St(m, "Summon", MakeClip("Boss", "Summon", 10, false), 60, 300);
        hurt = St(m, "Hurt", MakeClip("Boss", "Hurt", 10, false), 60, 370);
        var stun = St(m, "Stunned", MakeClip("Boss", "Stunned", 5, true), 60, 440);
        var enrage = St(m, "Enrage (Phase 2)", MakeClip("Boss", "Enrage", 6, false), 60, 510);
        dead = St(m, "Dead", MakeClip("Boss", "Dead", 6, false), 60, 580);
        m.defaultState = idle;
        Go(idle, move).If("Moving"); Go(move, idle).If("Moving", false);
        Any(m, dead).If("Dead");
        Any(m, enrage).If("Enrage").If("Dead", false);
        Any(m, stun).If("Stunned").If("Dead", false);
        Any(m, atk).If("Attack").If("Dead", false);
        Any(m, slash).If("Slash").If("Dead", false);
        Any(m, lunge).If("Lunge").If("Dead", false);
        Any(m, summon).If("Summon").If("Dead", false);
        Any(m, hurt).If("Hurt").If("Dead", false);
        foreach (var s in new[] { atk, slash, lunge, summon, hurt, enrage }) Go(s, idle, true);
        Go(stun, idle).If("Stunned", false);

        string ovPath = Anim + "Boss/Boss_Phase2.overrideController";
        AssetDatabase.DeleteAsset(ovPath);
        var ov = new AnimatorOverrideController(ac);
        void Swap(string n, float fps, bool loop) { ov["Boss_" + n] = MakeClip("Boss", n + "_Phase2", fps, loop); }
        Swap("Idle", 10, true); Swap("Move", 12, true); Swap("Attack", 10, false); Swap("Slash", 10, false); Swap("Lunge", 9.6f, false);
        Swap("Summon", 10, false); Swap("Hurt", 10, false); Swap("Stunned", 5, true); Swap("Dead", 6, false);
        AssetDatabase.CreateAsset(ov, ovPath);

        ac = Params(Anim + "Minion/Minion.controller", "Dead", "Attack,Hurt");
        m = ac.layers[0].stateMachine;
        m.entryPosition = new Vector3(-240, 0); m.anyStatePosition = new Vector3(-240, 160); m.exitPosition = new Vector3(-240, -100);
        var fly = St(m, "Run", MakeClip("Minion", "Run", 13, true), 0, 0);
        atk = St(m, "Attack", MakeClip("Minion", "Attack", 8, false), 60, 100);
        hurt = St(m, "Hurt", MakeClip("Minion", "Hurt", 9, false), 60, 180);
        dead = St(m, "Dead", MakeClip("Minion", "Dead", 12, false), 60, 260);
        m.defaultState = fly;
        Any(m, dead).If("Dead");
        Any(m, hurt).If("Hurt").If("Dead", false);
        Any(m, atk).If("Attack").If("Dead", false);
        Go(atk, fly, true); Go(hurt, fly, true);

        AssetDatabase.SaveAssets();
        return "animations ok";
    }

    static Material Lit { get { return Load<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat"); } }

    static Material ParticleMat(string name, string tex)
    {
        string p = "Assets/Art/Effects/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(p);
        var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, p); }
        mat.shader = sh;
        mat.mainTexture = Load<Texture2D>(tex);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    class PS
    {
        public Color a = Color.white, b = Color.white;
        public int burst = 20; public float rate = 0;
        public float life = 0.4f, speed = 4, size = 0.2f, gravity = 0, radius = 0.1f, arc = 360, angle = 0, drag = 0;
        public Vector2 box; public bool soft, stretch, loop, local, grow; public int order = 10; public string tex; public float spin;
    }

    static ParticleSystem Particles(GameObject go, PS s)
    {
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = s.loop ? 2 : 0.5f; main.loop = s.loop;
        main.startLifetime = new ParticleSystem.MinMaxCurve(s.life * 0.55f, s.life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(s.speed * 0.3f, s.speed);
        main.startSize = new ParticleSystem.MinMaxCurve(s.size * 0.5f, s.size);
        main.startColor = new ParticleSystem.MinMaxGradient(s.a, s.b);
        main.gravityModifier = s.gravity;
        main.simulationSpace = s.local ? ParticleSystemSimulationSpace.Local : ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.stopAction = s.loop ? ParticleSystemStopAction.None : ParticleSystemStopAction.Destroy;
        main.maxParticles = 300;
        var em = ps.emission;
        em.rateOverTime = s.rate;
        if (s.burst > 0) em.SetBursts(new[] { new ParticleSystem.Burst(0, (short)s.burst) });
        var sh = ps.shape;
        if (s.box != Vector2.zero) { sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(s.box.x, s.box.y, 0.01f); sh.rotation = new Vector3(-90, 0, 0); sh.scale = new Vector3(s.box.x, 0.01f, s.box.y); }
        else { sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = s.radius; sh.arc = s.arc; sh.rotation = new Vector3(0, 0, s.angle); }
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            s.loop ? new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.15f), new GradientAlphaKey(0, 1) } : new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.5f), new GradientAlphaKey(0, 1) });
        col.color = g;
        var sz = ps.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1, s.grow ? AnimationCurve.EaseInOut(0, 0.4f, 1, 1) : AnimationCurve.Linear(0, 1, 1, 0.15f));
        if (s.drag > 0) { var lv = ps.limitVelocityOverLifetime; lv.enabled = true; lv.drag = s.drag; }
        if (s.spin > 0)
        {
            main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-s.spin * Mathf.Deg2Rad, s.spin * Mathf.Deg2Rad);
            main.startSize = s.size; sz.enabled = false;
        }
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = s.tex != null ? ParticleMat("Particle_" + s.tex, "Assets/Art/Effects/" + s.tex + ".png") : s.soft ? ParticleMat("Particle_Soft", "Assets/Art/Effects/SoftCircle.png") : ParticleMat("Particle_Spark", "Assets/Art/Effects/Spark.png");
        if (s.stretch) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.06f; r.lengthScale = 1.4f; }
        r.sortingOrder = s.order;
        return ps;
    }

    static GameObject Child(GameObject parent, string name)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent.transform, false);
        return g;
    }

    static ParticleSystem Fx(string name, params PS[] layers)
    {
        var go = new GameObject(name);
        for (int i = 0; i < layers.Length; i++)
        {
            var ps = Particles(i == 0 ? go : Child(go, "Layer" + i), layers[i]);
            if (i > 0) { var mn = ps.main; mn.stopAction = ParticleSystemStopAction.None; }
        }
        return Save(go, "Effects/" + name).GetComponent<ParticleSystem>();
    }

    static GameObject Save(GameObject go, string name)
    {
        string p = Pre + name + ".prefab";
        var pf = PrefabUtility.SaveAsPrefabAsset(go, p);
        UnityEngine.Object.DestroyImmediate(go);
        return pf;
    }

    static Light2D PointLight(GameObject parent, Vector2 pos, Color c, float radius, float intensity)
    {
        var l = Child(parent, "Light").AddComponent<Light2D>();
        l.transform.localPosition = pos;
        l.lightType = Light2D.LightType.Point;
        l.color = c; l.intensity = intensity;
        l.pointLightInnerRadius = 0; l.pointLightOuterRadius = radius;
        return l;
    }

    static GameObject Actor(string name, int layer, Sprite sprite, string controller, int order, string tag)
    {
        var go = new GameObject(name) { layer = layer, tag = tag };
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite; sr.sharedMaterial = Lit; sr.sortingOrder = order;
        var an = go.AddComponent<Animator>();
        an.runtimeAnimatorController = Load<RuntimeAnimatorController>(controller);
        var rb = go.AddComponent<Rigidbody2D>();
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        go.AddComponent<AudioSource>().playOnAwake = false;
        return go;
    }

    static GameObject Zone(GameObject parent, string name, Vector2 pos, Vector2 size, int dmg, bool capsule)
    {
        var g = Child(parent, name);
        g.layer = EnemyAttackLayer;
        if (capsule) { var c = g.AddComponent<CapsuleCollider2D>(); c.isTrigger = true; c.offset = pos; c.size = size; }
        else { var c = g.AddComponent<BoxCollider2D>(); c.isTrigger = true; c.offset = pos; c.size = size; }
        Set(g.AddComponent<EnemyAttack>(), "damage", dmg);
        return g;
    }

    static PhysicsMaterial2D Slippery()
    {
        string p = "Assets/Settings/NoFriction.physicsMaterial2D";
        var pm = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(p);
        if (pm == null) { pm = new PhysicsMaterial2D("NoFriction") { friction = 0, bounciness = 0 }; AssetDatabase.CreateAsset(pm, p); }
        return pm;
    }

    static GameObject ProjectilePrefab(string name, string sprite, Color glow, Color core, int dmg, float radius, float scale)
    {
        var impact = Fx(name + "_Impact",
            new PS { a = glow, b = core, burst = 16, life = 0.4f, speed = 9, size = 0.16f, gravity = 0.6f, drag = 2, stretch = true },
            new PS { a = A(glow, 0.6f), b = A(glow, 0.4f), burst = 4, life = 0.3f, speed = 1f, size = 1.5f, soft = true, order = 9 });
        var go = new GameObject(name) { layer = EnemyAttackLayer };
        go.transform.localScale = new Vector3(scale, scale, 1);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Load<Sprite>("Assets/Art/Effects/" + sprite + ".png");
        sr.sharedMaterial = Load<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        sr.sortingOrder = 8;
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.useFullKinematicContacts = true;
        var cc = go.AddComponent<CircleCollider2D>();
        cc.isTrigger = true; cc.radius = radius;
        var trail = Particles(Child(go, "Trail"), new PS { a = glow, b = core, burst = 0, rate = 36, life = 0.4f, speed = 0.6f, size = 0.16f, radius = 0.3f, loop = true, order = 7 });
        var light = PointLight(go, Vector2.zero, glow, 2.5f, 0.35f);
        var source = go.AddComponent<AudioSource>(); source.playOnAwake = false;
        Set(go.AddComponent<Projectile>(), "damage", dmg, "trail", trail, "spriteRenderer", sr, "glow", light.gameObject, "explosionVFX", impact, "audioSource", source, "explosionSound", Clip("Sfx_Explosion"));
        return Save(go, name);
    }

    static Color A(Color c, float a) { return new Color(c.r, c.g, c.b, a); }

    static Material FlashMaterial()
    {
        string p = "Assets/Art/Effects/HitFlash.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (mat == null) { mat = new Material(Shader.Find("GUI/Text Shader")); AssetDatabase.CreateAsset(mat, p); }
        return mat;
    }

    public static string Prefabs()
    {
        Folder(Pre + "Effects");
        Color ember = C(255, 178, 96), emberL = C(255, 238, 206), amber = C(255, 160, 56), amberL = C(255, 246, 208), red = C(255, 44, 40), redL = C(255, 220, 160), gold = C(255, 214, 120);

        var slash = Fx("Player_Slash",
            new PS { a = ember, b = Color.white, burst = 14, life = 0.25f, speed = 13, size = 0.12f, radius = 0.5f, arc = 110, angle = -55, stretch = true, drag = 4 },
            new PS { a = A(ember, 0.3f), b = A(emberL, 0.2f), burst = 2, life = 0.18f, speed = 1, size = 1.6f, soft = true, order = 4 });
        var hit = Fx("Player_Hit",
            new PS { a = Color.white, b = ember, burst = 18, life = 0.3f, speed = 15, size = 0.18f, stretch = true, drag = 4 },
            new PS { a = A(Color.white, 0.8f), b = A(emberL, 0.6f), burst = 2, life = 0.12f, speed = 0, size = 2f, soft = true });
        var blockFx = Fx("Player_Block",
            new PS { a = gold, b = Color.white, burst = 12, life = 0.35f, speed = 8, size = 0.13f, gravity = 1.4f, stretch = true },
            new PS { a = A(gold, 0.5f), b = A(gold, 0.4f), burst = 2, life = 0.16f, speed = 0, size = 1.4f, soft = true });
        var parryFx = Fx("Player_Parry",
            new PS { a = Color.white, b = ember, burst = 34, life = 0.45f, speed = 18, size = 0.2f, stretch = true, drag = 4 },
            new PS { a = gold, b = Color.white, burst = 16, life = 0.6f, speed = 9, size = 0.14f, gravity = 1.6f, stretch = true },
            new PS { a = A(ember, 0.8f), b = A(Color.white, 0.7f), burst = 3, life = 0.2f, speed = 0, size = 4f, soft = true });
        var dust = Fx("Player_Dust",
            new PS { a = C(140, 150, 120, 0.6f), b = C(206, 216, 190, 0.5f), burst = 10, life = 0.4f, speed = 2.8f, size = 0.2f, radius = 0.25f, arc = 180, gravity = -0.05f, drag = 3 });

        var ghostGo = new GameObject("Ghost");
        var ghostSr = ghostGo.AddComponent<SpriteRenderer>(); ghostSr.sharedMaterial = Lit; ghostSr.sortingOrder = -1;
        var ghostPrefab = Save(ghostGo, "Ghost");

        var p = Actor("Player", Player, Frames(Chars + "Player/Player_Idle.png")[0], Anim + "Player/Player.controller", 5, "Player");
        var rb = p.GetComponent<Rigidbody2D>();
        rb.gravityScale = 3.8f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var cap = p.AddComponent<CapsuleCollider2D>();
        cap.size = V(0.6f, 1.45f); cap.offset = V(0, 0.73f); cap.sharedMaterial = Slippery();
        var ghost = p.AddComponent<AfterImage>();
        Set(ghost, "color", C(255, 90, 100, 0.45f), "ghostPrefab", ghostPrefab, "spriteRenderer", p.GetComponent<SpriteRenderer>());
        var sw = Child(p, "Sword");
        sw.layer = PlayerAttack; sw.transform.localPosition = V(1.45f, 1.05f);
        var sc = sw.AddComponent<BoxCollider2D>();
        sc.isTrigger = true; sc.size = V(2.7f, 2.1f);
        var pc = p.AddComponent<PlayerController>();
        var sword = sw.AddComponent<Sword>();
        Set(sword, "player", pc, "hitVFX", hit, "audioSource", p.GetComponent<AudioSource>(), "hitSound", Clip("Sfx_Hit"));
        Set(pc, "anim", p.GetComponent<Animator>(), "rb", rb, "spriteRenderer", p.GetComponent<SpriteRenderer>(), "sword", sword, "afterImage", ghost, "audioSource", p.GetComponent<AudioSource>(),
            "slashVFX", slash, "blockVFX", blockFx, "parryVFX", parryFx, "dustVFX", dust,
            "slashSound", Clip("Sfx_Slash"), "heavySlashSound", Clip("Sfx_HeavySlash"), "jumpSound", Clip("Sfx_Jump"), "dashSound", Clip("Sfx_Dash"),
            "blockSound", Clip("Sfx_Block"), "parrySound", Clip("Sfx_Parry"), "hurtSound", Clip("Sfx_PlayerHurt"));
        PointLight(p, V(0, 0.9f), C(255, 230, 200), 3f, 0.25f);
        Save(p, "Player");

        var dirt = Fx("Ground_Burst",
            new PS { a = C(92, 70, 52), b = C(112, 146, 92), burst = 26, life = 0.7f, speed = 8, size = 0.2f, gravity = 2.2f, arc = 100, angle = 40, radius = 0.4f },
            new PS { a = C(120, 110, 90, 0.45f), b = C(170, 180, 150, 0.3f), burst = 4, life = 0.5f, speed = 1.4f, size = 1.1f, arc = 180, soft = true, order = 9 });

        var mAtk = Fx("Minion_Attack", new PS { a = amber, b = amberL, burst = 14, life = 0.4f, speed = 4, size = 0.18f, drag = 2 });
        var mDie = Fx("Minion_Death",
            new PS { a = amber, b = amberL, burst = 26, life = 0.6f, speed = 7, size = 0.2f, gravity = -0.3f, drag = 2 },
            new PS { a = A(amber, 0.5f), b = A(amber, 0.3f), burst = 4, life = 0.4f, speed = 1, size = 1.8f, soft = true, order = 9 });
        var mi = Actor("Minion", Enemy, Frames(Chars + "Minion/Minion_Run.png")[0], Anim + "Minion/Minion.controller", 4, "Minion");
        mi.GetComponent<Rigidbody2D>().gravityScale = 3;
        var mc = mi.AddComponent<CapsuleCollider2D>();
        mc.sharedMaterial = Slippery(); mc.size = V(0.7f, 1.4f); mc.offset = V(0, 0.7f);
        var mz = Zone(mi, "ContactZone", V(0, 0.75f), V(0.6f, 1.1f), 6, true);
        PointLight(mi, V(0, 0.9f), amber, 3f, 0.6f);
        Set(mi.AddComponent<MinionController>(), "contactZone", mz, "anim", mi.GetComponent<Animator>(), "rb", mi.GetComponent<Rigidbody2D>(), "spriteRenderer", mi.GetComponent<SpriteRenderer>(), "flashMaterial", FlashMaterial(), "bodyCollider", mc,
            "attackVFX", mAtk, "deathVFX", mDie, "dirtVFX", dirt, "audioSource", mi.GetComponent<AudioSource>(), "deathSound", Clip("Sfx_MinionDeath"));
        var minion = Save(mi, "Minion");

        var seed1 = ProjectilePrefab("Seed", "Seed", amber, amberL, 10, 0.4f, 0.8f);
        var seed2 = ProjectilePrefab("Seed_Phase2", "Seed_Phase2", red, redL, 11, 0.4f, 0.8f);
        var thorn1 = ProjectilePrefab("Thorn", "Thorn", amber, amberL, 9, 0.2f, 1f);
        var thorn2 = ProjectilePrefab("Thorn_Phase2", "Thorn_Phase2", red, redL, 10, 0.2f, 1f);
        ParticleSystem Cast(string n, Color a, Color b) => Fx(n,
            new PS { a = a, b = b, burst = 22, life = 0.45f, speed = 10, size = 0.18f, drag = 3, stretch = true },
            new PS { a = A(a, 0.6f), b = A(a, 0.4f), burst = 3, life = 0.25f, speed = 0.5f, size = 2.6f, soft = true, order = 9 });
        var cast1 = Cast("Boss_Cast", amber, amberL);
        var cast2 = Cast("Boss_Cast_Phase2", red, redL);
        var bossSlash = Fx("Boss_Slash", new PS { a = amber, b = Color.white, burst = 22, life = 0.3f, speed = 16, size = 0.16f, radius = 0.9f, arc = 120, angle = -60, stretch = true, drag = 4 });
        var glint = Fx("Boss_Glint",
            new PS { a = Color.white, b = Color.white, burst = 2, life = 0.28f, speed = 0, size = 3.2f, soft = true, order = 12 },
            new PS { a = Color.white, b = amber, burst = 10, life = 0.3f, speed = 12, size = 0.1f, stretch = true, drag = 2, order = 12 });
        var vanish = Fx("Boss_Vanish",
            new PS { a = C(8, 10, 16, 0.95f), b = C(60, 12, 20, 0.85f), burst = 26, life = 0.55f, speed = 3.5f, size = 0.9f, soft = true, radius = 0.6f, drag = 2 },
            new PS { a = red, b = redL, burst = 14, life = 0.5f, speed = 6, size = 0.14f, radius = 0.6f, drag = 2 });
        var enrageFx = Fx("Boss_Enrage",
            new PS { a = red, b = redL, burst = 90, life = 0.9f, speed = 20, size = 0.26f, drag = 2.5f, radius = 0.5f, stretch = true },
            new PS { a = A(red, 0.6f), b = C(255, 160, 90, 0.4f), burst = 10, life = 0.5f, speed = 4, size = 5, soft = true, order = 9 });
        var deathFx = Fx("Boss_Death",
            new PS { a = red, b = redL, burst = 36, life = 1.2f, speed = 7, size = 0.22f, gravity = -0.25f, drag = 1.5f, radius = 0.4f },
            new PS { a = C(8, 10, 16, 0.9f), b = C(30, 12, 20, 0.8f), burst = 22, life = 1.8f, speed = 3, size = 1.1f, gravity = -0.15f, drag = 1.5f, radius = 0.8f, soft = true, order = 9 });

        var b = Actor("Boss", Enemy, Frames(Chars + "Boss/Boss_Idle.png")[0], Anim + "Boss/Boss.controller", 0, "Boss");
        rb = b.GetComponent<Rigidbody2D>();
        rb.mass = 50; rb.gravityScale = 3;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        cap = b.AddComponent<CapsuleCollider2D>();
        cap.size = V(1.7f, 4.2f); cap.offset = V(0, 2.1f); cap.sharedMaterial = Slippery();
        var bz = Zone(b, "ContactZone", V(0, 1.4f), V(0.9f, 2.6f), 6, true);
        var claw = Zone(b, "ClawZone", V(1.6f, 1.3f), V(3.4f, 2.8f), 14, false);
        var lunge = Zone(b, "LungeZone", V(1.2f, 1.1f), V(3f, 2f), 16, false);
        var cp = Child(b, "CastPoint"); cp.transform.localPosition = V(1.4f, 2.8f);
        var aura = Child(b, "Phase2Aura");
        aura.transform.localPosition = V(0, 0.2f);
        Particles(aura, new PS { a = red, b = redL, burst = 0, rate = 30, life = 1.1f, speed = 3f, size = 0.18f, box = V(2.6f, 0.4f), loop = true, order = -1 });
        PointLight(aura, V(0, 2), red, 7, 0.35f);
        PointLight(b, V(0.3f, 2.8f), C(255, 230, 200), 4f, 0.2f);
        ghost = b.AddComponent<AfterImage>();
        Set(ghost, "color", C(90, 30, 40, 0.5f), "ghostPrefab", ghostPrefab, "spriteRenderer", b.GetComponent<SpriteRenderer>());
        var bc = b.AddComponent<BossController>();
        Set(claw.GetComponent<EnemyAttack>(), "boss", bc);
        Set(lunge.GetComponent<EnemyAttack>(), "boss", bc);
        Set(bc, "anim", b.GetComponent<Animator>(), "spriteRenderer", b.GetComponent<SpriteRenderer>(), "flashMaterial", FlashMaterial(), "audioSource", b.GetComponent<AudioSource>(), "afterImage", ghost,
            "phase2Animator", Load<AnimatorOverrideController>(Anim + "Boss/Boss_Phase2.overrideController"), "phase2Aura", aura, "castPoint", cp.transform,
            "contactZone", bz, "clawZone", claw, "lungeZone", lunge,
            "seedPrefab", seed1, "thornPrefab", thorn1, "seedPrefabPhase2", seed2, "thornPrefabPhase2", thorn2, "minionPrefab", minion,
            "castVFX", cast1, "castVFXPhase2", cast2, "slashVFX", bossSlash, "glintVFX", glint, "vanishVFX", vanish, "enrageVFX", enrageFx, "deathVFX", deathFx,
            "castSound", Clip("Sfx_Cast"), "clawSound", Clip("Sfx_Claw"), "glintSound", Clip("Sfx_Glint"), "lungeSound", Clip("Sfx_Lunge"), "vanishSound", Clip("Sfx_Vanish"),
            "summonSound", Clip("Sfx_Summon"), "roarSound", Clip("Sfx_Roar"), "deathSound", Clip("Sfx_BossDeath"));
        Save(b, "Boss");
        AssetDatabase.SaveAssets();
        return "prefabs ok";
    }

    static SpriteRenderer Spr(GameObject parent, string name, string path, Vector2 pos, int order, float tiledWidth)
    {
        var g = Child(parent, name);
        g.transform.position = pos;
        var r = g.AddComponent<SpriteRenderer>();
        r.sprite = Load<Sprite>(path); r.sharedMaterial = Lit; r.sortingOrder = order;
        if (tiledWidth > 0) { r.drawMode = SpriteDrawMode.Tiled; r.size = V(tiledWidth, r.sprite.bounds.size.y); }
        return r;
    }

    static RectTransform UI(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.gameObject.layer = 5;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size;
        return rt;
    }

    static Image Img(RectTransform rt, string sprite, Color c, Image.Type type)
    {
        var i = rt.gameObject.AddComponent<Image>();
        if (sprite != null) i.sprite = Load<Sprite>("Assets/Art/UI/" + sprite + ".png");
        i.color = c; i.type = type; i.raycastTarget = false;
        if (type == Image.Type.Sliced) i.pixelsPerUnitMultiplier = 1f;
        return i;
    }

    static TMP_FontAsset pixelFont;

    static TextMeshProUGUI Txt(RectTransform rt, string s, float size, Color c, TextAlignmentOptions al)
    {
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = pixelFont;
        t.text = s; t.fontSize = size; t.color = c; t.alignment = al; t.fontStyle = FontStyles.Normal; t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    static void Stretch(RectTransform r, float inset = 0, float insetY = 0)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = V(inset, insetY); r.offsetMax = V(-inset, -insetY);
    }

    static void Bar(Transform canvas, string name, string label, Component owner, int health, bool right, float width)
    {
        Vector2 a = V(right ? 1 : 0, 1);
        var root = UI(canvas, name, a, a, V(right ? -40 : 40, -30), V(width, 96));
        var al = right ? TextAlignmentOptions.BottomRight : TextAlignmentOptions.BottomLeft;
        Txt(UI(root, "Name", V(0.5f, 1), V(0.5f, 1), Vector2.zero, V(width - 16, 40)), label, 36, C(250, 226, 190), al);
        var frame = UI(root, "Frame", V(0.5f, 0), V(0.5f, 0), Vector2.zero, V(width, 50));
        Img(frame, "BarFrame", Color.white, Image.Type.Sliced);
        Image Fill(string n, string file, Color c)
        {
            var r = UI(frame, n, V(0.5f, 0.5f), V(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(r, 18, 13);
            var i = Img(r, file, c, Image.Type.Filled);
            i.fillMethod = Image.FillMethod.Horizontal; i.fillOrigin = right ? 1 : 0;
            return i;
        }
        var trail = Fill("DamageTrail", "BarFill", C(255, 244, 220));
        var fill = Fill("Fill", right ? "BarFill_Boss" : "BarFill_Player", Color.white);
        var vr = UI(frame, "Value", V(0.5f, 0.5f), V(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Stretch(vr);
        var val = Txt(vr, health + " / " + health, 27, Color.white, TextAlignmentOptions.Center);
        Set(owner, "HPBar", fill, "HPBarTrail", trail, "HPText", val);
    }

    public static string Scene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject Root(string n) => new GameObject(n);

        var camGo = Root("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = 5.625f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = C(158, 186, 168);
        camGo.transform.position = new Vector3(-5, 3.6f, -10);
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
        cam.allowHDR = true; cam.allowMSAA = false;
        var pixel = camGo.AddComponent<PixelPerfectCamera>();
        pixel.assetsPPU = 32; pixel.refResolutionX = 640; pixel.refResolutionY = 360;
        pixel.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture; pixel.cropFrame = PixelPerfectCamera.CropFrame.StretchFill;
        var follow = camGo.AddComponent<CameraFollow>();
        void Weather(string n, Vector3 pos, float angle, PS s)
        {
            var w = Child(camGo, n);
            w.transform.localPosition = pos; w.transform.localRotation = Quaternion.Euler(0, 0, angle);
            Particles(w, s);
            var mn = w.GetComponent<ParticleSystem>().main; mn.prewarm = true;
        }
        Weather("Falling Leaves", new Vector3(3, 7, 10), 0, new PS { a = C(214, 120, 58, 0.9f), b = C(132, 160, 92, 0.9f), burst = 0, rate = 3, life = 9, speed = 0.4f, size = 0.32f, gravity = 0.03f, box = V(30, 1), loop = true, tex = "Leaf", spin = 120, order = -8 });
        Weather("Drifting Mist", new Vector3(0, -2.2f, 10), 0, new PS { a = C(206, 228, 212, 0.1f), b = C(232, 242, 234, 0.06f), burst = 0, rate = 3, life = 8, speed = 0.5f, size = 5f, box = V(26, 2), loop = true, soft = true, grow = true, order = 11 });

        string vp = "Assets/Settings/BossFightVolume.asset";
        AssetDatabase.DeleteAsset(vp);
        var prof = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(prof, vp);
        T Add<T>() where T : VolumeComponent { var c = prof.Add<T>(false); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, prof); return c; }
        var bloom = Add<Bloom>(); bloom.threshold.Override(1f); bloom.intensity.Override(0.45f); bloom.scatter.Override(0.6f);
        var grade = Add<ColorAdjustments>(); grade.contrast.Override(4f); grade.saturation.Override(0f); grade.postExposure.Override(0.05f);
        var vig = Add<Vignette>(); vig.intensity.Override(0.2f); vig.smoothness.Override(0.5f);
        var chroma = Add<ChromaticAberration>(); chroma.intensity.Override(0.06f);
        EditorUtility.SetDirty(prof);
        var vol = Root("Global Volume").AddComponent<Volume>();
        vol.isGlobal = true; vol.sharedProfile = prof;
        var gl = Root("Global Light 2D").AddComponent<Light2D>();
        gl.lightType = Light2D.LightType.Global; gl.intensity = 1f; gl.color = Color.white;

        var bg = Root("Background");
        GameObject Layer(string n, string file, float y, int order, float fx, float shade = 1f)
        {
            var r = Spr(bg, n, "Assets/Art/Background/Background_" + file + ".png", V(0, y), order, 1);
            r.color = new Color(shade, shade, shade);
            float tile = r.sprite.bounds.size.x;
            r.size = V(tile * 3, r.sprite.bounds.size.y);
            Set(r.gameObject.AddComponent<ParallaxController>(), "cam", camGo.transform, "parallaxEffect", fx);
            return r.gameObject;
        }
        Layer("Sky", "Sky", 3.6f, -100, 1f);
        Layer("Trees Far", "TreesFar", -2.3f, -95, 0.85f);
        Layer("Mist Far", "Fog", -0.6f, -92, 0.75f).GetComponent<SpriteRenderer>().color = new Color(1, 1, 1, 0.5f);
        Layer("Trees Middle", "TreesMiddle", -1.9f, -90, 0.65f);
        Layer("Trees Near", "TreesNear", -1.4f, -85, 0.4f);
        Layer("Trees Close", "TreesClose", -0.8f, -70, 0.15f);
        Layer("Bushes", "Bushes", -0.4f, -60, 0.06f);
        Layer("Mist Front", "Fog", -2.8f, 12, -0.1f).GetComponent<SpriteRenderer>().color = new Color(1, 1, 1, 0.15f);
        Layer("Foreground", "Foreground", -2.9f, 50, -0.25f);

        var arena = Root("Arena");
        var ground = Spr(arena, "Ground", "Assets/Art/Environment/Ground.png", V(0, 0), -5, 48);
        ground.gameObject.layer = Ground; ground.gameObject.tag = "Ground";
        var gc = ground.gameObject.AddComponent<BoxCollider2D>();
        gc.size = V(48, 2); gc.offset = V(0, -1);
        foreach (int s in new[] { -1, 1 })
        {
            var w = Child(arena, s < 0 ? "Wall Left" : "Wall Right");
            w.layer = Ground; w.transform.position = V(s * 15.5f, 8);
            w.AddComponent<BoxCollider2D>().size = V(1, 20);
            Spr(arena, s < 0 ? "Cliff Left" : "Cliff Right", "Assets/Art/Environment/Cliff.png", V(s * 16.5f, 5.5f), -4, 0).flipX = s < 0;
            var pl = Spr(arena, s < 0 ? "Platform Left" : "Platform Right", "Assets/Art/Environment/Platform.png", V(s * 7.5f, 2.3f), -6, 0);
            pl.gameObject.layer = Platform; pl.gameObject.tag = "Ground";
            var box = pl.gameObject.AddComponent<BoxCollider2D>();
            box.size = V(3.7f, 0.3f); box.offset = V(0, -0.15f); box.usedByEffector = true;
            var pe = pl.gameObject.AddComponent<PlatformEffector2D>();
            pe.useOneWay = true; pe.surfaceArc = 170; pe.useSideFriction = false;
        }

        var player = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(Pre + "Player.prefab"));
        player.transform.position = V(-6, 0.02f);
        var boss = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(Pre + "Boss.prefab"));
        boss.transform.position = V(3.5f, 0.02f);
        boss.transform.localScale = new Vector3(-1, 1, 1);
        var pc = player.GetComponent<PlayerController>();
        var bc = boss.GetComponent<BossController>();
        Set(follow, "player", player.transform, "boss", boss.transform);

        var music = Root("Music").AddComponent<AudioSource>();
        music.clip = Song("Spear Of Justice"); music.loop = true; music.playOnAwake = true; music.volume = 0.45f;

        pixelFont = SamuraiFont.Get();
        var cgo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)) { layer = 5 };
        cgo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var cs = cgo.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = V(1920, 1080); cs.matchWidthOrHeight = 0.5f;
        Transform ct = cgo.transform;
        Bar(ct, "Player Health", "AKIRA", pc, 150, false, 560);
        Bar(ct, "Boss Health", "WOODEN ARAKOCRA", bc, 450, true, 860);
        var hint = UI(ct, "Controls Hint", V(0.5f, 0), V(0.5f, 0), V(0, 26), V(1800, 44));
        string k = "<color=#FFD68C>";
        Txt(hint, k + "A D</color>  move      " + k + "SPACE</color>  jump      " + k + "J</color>  slash      " + k + "K</color>  block / parry      " + k + "SHIFT</color>  dash      " + k + "ESC</color>  pause", 27, C(250, 232, 214), TextAlignmentOptions.Center);

        var flash = UI(ct, "Flash", V(0.5f, 0.5f), V(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Stretch(flash);
        var flashImg = Img(flash, null, new Color(1, 1, 1, 0), Image.Type.Simple);
        var banner = Txt(UI(ct, "Banner", V(0.5f, 0.5f), V(0.5f, 0.5f), V(0, 190), V(1400, 170)), "", 108, Color.white, TextAlignmentOptions.Center);
        banner.characterSpacing = 11.11f;

        var end = UI(ct, "End Screen", V(0.5f, 0.5f), V(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Stretch(end);
        Img(end, null, C(8, 16, 14, 0.76f), Image.Type.Simple).raycastTarget = true;
        var panel = UI(end, "Panel", V(0.5f, 0.5f), V(0.5f, 0.5f), V(0, 10), V(860, 520));
        Img(panel, "Panel", Color.white, Image.Type.Sliced);
        var title = Txt(UI(panel, "Title", V(0.5f, 1), V(0.5f, 1), V(0, -56), V(820, 140)), "YOU WIN", 108, C(255, 214, 140), TextAlignmentOptions.Center);
        var msg = Txt(UI(panel, "Message", V(0.5f, 1), V(0.5f, 1), V(0, -200), V(820, 110)), "The forest is quiet again.", 36, C(236, 220, 230), TextAlignmentOptions.Top);
        var btn = UI(panel, "Restart Button", V(0.5f, 0), V(0.5f, 0), V(0, 92), V(340, 92));
        var bi = Img(btn, "Panel", C(196, 236, 222), Image.Type.Sliced);
        bi.raycastTarget = true;
        var button = btn.gameObject.AddComponent<Button>();
        var cb = button.colors; cb.normalColor = Color.white; cb.highlightedColor = C(255, 226, 150); cb.pressedColor = C(190, 150, 120); cb.selectedColor = Color.white; button.colors = cb;
        var lt = UI(btn, "Label", V(0.5f, 0.5f), V(0.5f, 0.5f), Vector2.zero, Vector2.zero); Stretch(lt);
        Txt(lt, "RESTART", 36, C(255, 236, 206), TextAlignmentOptions.Center);
        Txt(UI(panel, "Key Hint", V(0.5f, 0), V(0.5f, 0), V(0, 40), V(600, 36)), "or press R", 27, C(190, 170, 196), TextAlignmentOptions.Center);

        var pause = UI(ct, "Pause Screen", V(0.5f, 0.5f), V(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Stretch(pause);
        Img(pause, null, C(8, 16, 14, 0.76f), Image.Type.Simple).raycastTarget = true;
        var pp = UI(pause, "Panel", V(0.5f, 0.5f), V(0.5f, 0.5f), V(0, 10), V(900, 520));
        Img(pp, "Panel", Color.white, Image.Type.Sliced);
        Txt(UI(pp, "Title", V(0.5f, 1), V(0.5f, 1), V(0, -56), V(820, 140)), "PAUSED", 108, C(255, 214, 140), TextAlignmentOptions.Center);
        Txt(UI(pp, "Keys", V(0.5f, 1), V(1, 1), V(-24, -206), V(400, 200)), "A  D\nSPACE\nJ  /  LEFT CLICK\nK  /  RIGHT CLICK\nSHIFT", 27, C(255, 214, 140), TextAlignmentOptions.TopRight);
        Txt(UI(pp, "Actions", V(0.5f, 1), V(0, 1), V(24, -206), V(400, 200)), "move\njump\nslash  (3 hit combo)\nblock  (tap in time = parry)\ndash", 27, C(236, 220, 230), TextAlignmentOptions.TopLeft);
        Txt(UI(pp, "Key Hint", V(0.5f, 0), V(0.5f, 0), V(0, 44), V(800, 40)), "ESC  continue          R  restart", 27, C(190, 170, 196), TextAlignmentOptions.Center);

        var gm = Root("GameManager").AddComponent<GameManager>();
        var gmSource = gm.gameObject.AddComponent<AudioSource>(); gmSource.playOnAwake = false;
        var ui = cgo.AddComponent<UIManager>();
        Set(ui, "endScreen", end.gameObject, "titleText", title, "messageText", msg, "bannerText", banner, "flashImage", flashImg, "controlsHint", hint.gameObject, "pauseScreen", pause.gameObject);
        Set(gm, "uiManager", ui, "music", music, "phase2Music", Song("Battle Against A True Hero"), "audioSource", gmSource, "winSound", Clip("Sfx_Win"), "loseSound", Clip("Sfx_Lose"));
        UnityEventTools.AddPersistentListener(button.onClick, gm.RestartTheGame);
        Set(pc, "gameManager", gm, "uiManager", ui, "cameraFollow", follow);
        Set(bc, "gameManager", gm, "uiManager", ui, "cameraFollow", follow, "player", pc);
        end.gameObject.SetActive(false);
        pause.gameObject.SetActive(false);

        var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        EditorSceneManager.SaveScene(scene, "Assets/Scenes/BossFight.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/BossFight.unity", true) };
        AssetDatabase.SaveAssets();
        return "scene ok";
    }
}
