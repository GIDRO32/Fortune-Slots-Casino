using System.Collections.Generic;
using UnityEngine;

// All the particle effects of the game. They are built in code, so there are no prefabs to assign:
// call GameFX.Coins(position, 20) and the coins fly out.
//
// Positions are in world space. Every canvas is drawn by the camera, so transform.position works
// for UI objects as well. "order" is the sorting order: use a number above the canvas to cover it.
public static class GameFX
{
    const float Depth = -1f; // in front of the sprites, which are at 0

    static readonly Color Gold = new Color(1f, 0.8f, 0.2f);
    static readonly Color[] Party =
    {
        new Color(1f, 0.3f, 0.45f), new Color(1f, 0.8f, 0.2f), new Color(0.35f, 0.9f, 0.55f),
        new Color(0.3f, 0.75f, 1f), new Color(0.8f, 0.45f, 1f)
    };

    static readonly Dictionary<FXShape, Material> materials = new Dictionary<FXShape, Material>();
    static readonly Dictionary<string, ParticleSystem> systems = new Dictionary<string, ParticleSystem>();
    static Transform root; // belongs to the current scene, so the effects disappear with it

    // Needed when "Enter Play Mode Options" skips the domain reload: statics would keep dead objects.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        materials.Clear();
        systems.Clear();
        root = null;
    }

    // ---- Bursts ----

    // A fountain of spinning coins.
    public static void Coins(Vector3 position, int count, int order)
    {
        ParticleSystem ps = Get("Coins", FXShape.Coin, order, p =>
        {
            Set(p, life: (1.1f, 1.7f), speed: (3.5f, 7f), size: (0.2f, 0.34f), gravity: 1.3f);
            Colors(p, Gold, new Color(1f, 0.9f, 0.45f));
            Cone(p, 28f, 0.15f);
            Tumble(p, 500f);
            FadeOut(p, 0.8f);
        });
        Emit(ps, position, count);
        Sparkles(position, Mathf.Min(count, 14), Gold, order, 0.7f);
    }

    // Paper confetti that shoots out, slows down and drifts to the floor.
    public static void Confetti(Vector3 position, int count, int order)
    {
        ParticleSystem ps = Get("Confetti", FXShape.Square, order, p =>
        {
            Set(p, life: (2.2f, 3.4f), speed: (6f, 15f), size: (0.1f, 0.2f), gravity: 0.35f);
            RandomColors(p, Party);
            Cone(p, 26f, 0.2f);
            Tumble(p, 420f);
            Drag(p, 2.2f);
            FadeOut(p, 0.8f);
        });
        Emit(ps, position, count);
    }

    // Twinkles scattered around a point.
    public static void Sparkles(Vector3 position, int count, Color color, int order, float radius = 0.4f)
    {
        ParticleSystem ps = Get("Sparkles", FXShape.Star, order, p =>
        {
            Set(p, life: (0.4f, 0.9f), speed: (0.1f, 0.7f), size: (0.15f, 0.45f), gravity: -0.03f);
            Circle(p, radius);
            Spin(p, 60f);
            Twinkle(p);
        });
        var shape = ps.shape;
        shape.radius = radius;
        Emit(ps, position, count, color);
    }

    // Sharp sparks for blows and for reels that lock in place.
    public static void Hit(Vector3 position, int count, Color color, int order)
    {
        ParticleSystem ps = Get("Hit", FXShape.Glow, order, p =>
        {
            Set(p, life: (0.18f, 0.4f), speed: (3f, 7f), size: (0.08f, 0.14f), gravity: 0.4f);
            Circle(p, 0.05f);
            Drag(p, 4f);
            Stretch(p);
            FadeOut(p, 0.4f);
        });
        Emit(ps, position, count, color);
    }

    // Green crosses floating up from a healed card.
    public static void Heal(Vector3 position, int order, Color color)
    {
        ParticleSystem ps = Get("Heal", FXShape.Plus, order, p =>
        {
            Set(p, life: (0.7f, 1.2f), speed: (0f, 0.2f), size: (0.14f, 0.28f), gravity: -0.18f);
            Box(p, new Vector3(0.9f, 1.1f, 0f));
            Twinkle(p);
        });
        Emit(ps, position, 14, color);
        Ring(position, color, order, 1.6f);
    }

    // One ring that opens up around a point.
    public static void Ring(Vector3 position, Color color, int order, float size)
    {
        ParticleSystem ps = Get("Ring", FXShape.Ring, order, p =>
        {
            Set(p, life: (0.45f, 0.45f), speed: (0f, 0f), size: (1f, 1f), gravity: 0f);
            NoShape(p);
            Grow(p);
            FadeOut(p, 0.2f);
        });
        var main = ps.main;
        main.startSize = size;
        Emit(ps, position, 1, color);
    }

    // Puff of dust when a card is knocked out.
    public static void Smoke(Vector3 position, int count, int order)
    {
        ParticleSystem ps = Get("Smoke", FXShape.Glow, order, p =>
        {
            Set(p, life: (0.5f, 1f), speed: (0.4f, 1.4f), size: (0.5f, 1.1f), gravity: -0.05f);
            Colors(p, new Color(0.75f, 0.75f, 0.8f, 0.55f), new Color(0.45f, 0.45f, 0.5f, 0.45f));
            Circle(p, 0.25f);
            Grow(p);
            FadeOut(p, 0.1f);
        });
        Emit(ps, position, count);
    }

    // Fireball, flying rocks and a shock wave. "scale" 1 suits a meteor, 2 the ship itself.
    public static void Explosion(Vector3 position, float scale, int order)
    {
        ParticleSystem fire = Get("Fire" + scale, FXShape.Glow, order, p =>
        {
            Set(p, life: (0.25f, 0.6f), speed: (0.5f * scale, 2.6f * scale), size: (0.35f * scale, 0.9f * scale), gravity: 0f);
            Colors(p, new Color(1f, 0.85f, 0.35f), new Color(1f, 0.35f, 0.1f));
            Circle(p, 0.1f * scale);
            Shrink(p);
            FadeOut(p, 0.3f);
        });
        ParticleSystem rocks = Get("Rocks" + scale, FXShape.Rock, order, p =>
        {
            Set(p, life: (0.5f, 1f), speed: (1.5f * scale, 4f * scale), size: (0.1f, 0.26f), gravity: 0.25f);
            Colors(p, new Color(0.85f, 0.83f, 0.78f), new Color(0.55f, 0.53f, 0.5f));
            Circle(p, 0.15f * scale);
            Spin(p, 400f);
            Shrink(p);
        });
        Smoke(position, Mathf.RoundToInt(5 * scale), order);
        Emit(rocks, position, Mathf.RoundToInt(10 * scale));
        Emit(fire, position, Mathf.RoundToInt(16 * scale));
        Ring(position, new Color(1f, 0.75f, 0.4f, 0.8f), order, 1.8f * scale);
    }

    // One dust particle behind a meteor; called repeatedly while it falls.
    public static void MeteorDust(Vector3 position, int order)
    {
        ParticleSystem ps = Get("MeteorDust", FXShape.Glow, order, p =>
        {
            Set(p, life: (0.35f, 0.7f), speed: (0f, 0.3f), size: (0.25f, 0.5f), gravity: 0f);
            Colors(p, new Color(1f, 0.6f, 0.3f, 0.5f), new Color(0.7f, 0.65f, 0.65f, 0.4f));
            Circle(p, 0.15f);
            Shrink(p);
            FadeOut(p, 0.1f);
        });
        Emit(ps, position, 1);
    }

    // ---- Effects that run all the time ----

    // Engine flame attached to the ship.
    public static ParticleSystem Thruster(Transform ship, Vector3 offset, int order)
    {
        ParticleSystem ps = Create("Thruster", FXShape.Glow, order, p =>
        {
            Set(p, life: (0.18f, 0.4f), speed: (2.5f, 4.5f), size: (0.16f, 0.32f), gravity: 0f);
            Colors(p, new Color(0.45f, 0.85f, 1f), new Color(0.3f, 0.45f, 1f));
            Cone(p, 7f, 0.05f);
            Shrink(p);
            FadeOut(p, 0.2f);
        });
        ps.transform.SetParent(ship, false);
        ps.transform.localScale = Vector3.one; // the particles ignore the scale of the ship
        ps.transform.position = ship.position + offset;
        ps.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // the flame points down
        Rate(ps, 70f);
        return ps;
    }

    // Slow golden dust behind the UI.
    public static void Ambience(Color color, float rate, int order)
    {
        ParticleSystem ps = Create("Ambience", FXShape.Star, order, p =>
        {
            Set(p, life: (3f, 6f), speed: (0f, 0.1f), size: (0.08f, 0.26f), gravity: -0.012f);
            Colors(p, color, Color.white);
            Box(p, new Vector3(6f, 10f, 0f));
            Spin(p, 25f);
            Twinkle(p);
        });
        ps.transform.position = new Vector3(0f, 0f, Depth);
        Rate(ps, rate);
        Prewarm(ps);
    }

    // Stars rushing past the ship.
    public static ParticleSystem SpeedLines(int order)
    {
        ParticleSystem ps = Create("SpeedLines", FXShape.Glow, order, p =>
        {
            Set(p, life: (1.2f, 2f), speed: (8f, 13f), size: (0.04f, 0.08f), gravity: 0f);
            Colors(p, new Color(1f, 1f, 1f, 0.5f), new Color(0.6f, 0.8f, 1f, 0.25f));
            Box(p, new Vector3(6f, 0.1f, 0f));
            Stretch(p);
        });
        ps.transform.position = new Vector3(0f, 6.5f, Depth);
        ps.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        Rate(ps, 9f);
        return ps;
    }

    // ---- Building blocks ----

    static ParticleSystem Get(string name, FXShape shape, int order, System.Action<ParticleSystem> setup)
    {
        string key = name + "@" + order;
        ParticleSystem ps;
        if (systems.TryGetValue(key, out ps) && ps != null) return ps;
        ps = Create(name, shape, order, setup);
        systems[key] = ps;
        return ps;
    }

    static ParticleSystem Create(string name, FXShape shape, int order, System.Action<ParticleSystem> setup)
    {
        if (root == null) root = new GameObject("GameFX").transform;
        var holder = new GameObject(name);
        holder.SetActive(false); // no particles until everything is configured
        holder.transform.SetParent(root, false);

        ParticleSystem ps = holder.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.maxParticles = 600;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Local;
        var emission = ps.emission;
        emission.rateOverTime = 0f;

        var renderer = holder.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = MaterialFor(shape);
        renderer.sortingOrder = order;

        setup(ps);
        holder.SetActive(true);
        return ps;
    }

    static Material MaterialFor(FXShape shape)
    {
        Material material;
        if (materials.TryGetValue(shape, out material) && material != null) return material;
        material = new Material(Shader.Find("Sprites/Default"));
        material.name = "FX " + shape;
        material.mainTexture = FXShapes.Create(shape);
        materials[shape] = material;
        return material;
    }

    static void Emit(ParticleSystem ps, Vector3 position, int count)
    {
        ps.transform.position = new Vector3(position.x, position.y, Depth);
        ps.Emit(count);
    }

    static void Emit(ParticleSystem ps, Vector3 position, int count, Color color)
    {
        var main = ps.main;
        main.startColor = color;
        Emit(ps, position, count);
    }

    static void Set(ParticleSystem ps, (float, float) life, (float, float) speed, (float, float) size, float gravity)
    {
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life.Item1, life.Item2);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed.Item1, speed.Item2);
        main.startSize = new ParticleSystem.MinMaxCurve(size.Item1, size.Item2);
        main.gravityModifier = gravity;
    }

    static void Colors(ParticleSystem ps, Color a, Color b)
    {
        var main = ps.main;
        main.startColor = new ParticleSystem.MinMaxGradient(a, b);
    }

    static void RandomColors(ParticleSystem ps, Color[] colors)
    {
        var keys = new GradientColorKey[colors.Length];
        for (int i = 0; i < colors.Length; i++) keys[i] = new GradientColorKey(colors[i], (i + 1f) / colors.Length);
        var gradient = new Gradient { mode = GradientMode.Fixed };
        gradient.SetKeys(keys, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        var main = ps.main;
        main.startColor = new ParticleSystem.MinMaxGradient(gradient) { mode = ParticleSystemGradientMode.RandomColor };
    }

    static void Rate(ParticleSystem ps, float perSecond)
    {
        var emission = ps.emission;
        emission.rateOverTime = perSecond;
    }

    static void Prewarm(ParticleSystem ps)
    {
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.prewarm = true;
        ps.Play();
    }

    // -- Shapes: cones point up, circles spread over the screen plane --

    static void Cone(ParticleSystem ps, float angle, float radius)
    {
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = angle;
        shape.radius = radius;
        ps.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
    }

    static void Circle(ParticleSystem ps, float radius)
    {
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = radius;
    }

    static void Box(ParticleSystem ps, Vector3 size)
    {
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = size;
    }

    static void NoShape(ParticleSystem ps)
    {
        var shape = ps.shape;
        shape.enabled = false;
    }

    // -- Behaviour over the life of a particle --

    static void FadeOut(ParticleSystem ps, float start)
    {
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, start), new GradientAlphaKey(0f, 1f) });
        var color = ps.colorOverLifetime;
        color.enabled = true;
        color.color = gradient;
    }

    static void SizeCurve(ParticleSystem ps, params Keyframe[] keys)
    {
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(keys));
    }

    static void Grow(ParticleSystem ps)
    {
        SizeCurve(ps, new Keyframe(0f, 0.2f, 0f, 3f), new Keyframe(1f, 1f, 0f, 0f));
    }

    static void Shrink(ParticleSystem ps)
    {
        SizeCurve(ps, new Keyframe(0f, 1f), new Keyframe(1f, 0f));
    }

    static void Twinkle(ParticleSystem ps)
    {
        SizeCurve(ps, new Keyframe(0f, 0f), new Keyframe(0.35f, 1f), new Keyframe(1f, 0f));
    }

    static void Drag(ParticleSystem ps, float amount)
    {
        var limit = ps.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.limit = 100f; // no speed limit, only air resistance
        limit.dampen = 0f;
        limit.drag = amount;
        limit.multiplyDragByParticleSize = false;
        limit.multiplyDragByParticleVelocity = false;
    }

    static void Spin(ParticleSystem ps, float degreesPerSecond)
    {
        var main = ps.main;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        var rotation = ps.rotationOverLifetime;
        rotation.enabled = true;
        float radians = degreesPerSecond * Mathf.Deg2Rad;
        rotation.z = new ParticleSystem.MinMaxCurve(-radians, radians);
    }

    // Spins around all the axes, which makes coins and confetti look like they flip in the air.
    static void Tumble(ParticleSystem ps, float degreesPerSecond)
    {
        var angle = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        var main = ps.main;
        main.startRotation3D = true;
        main.startRotationX = angle;
        main.startRotationY = angle;
        main.startRotationZ = angle;
        float radians = degreesPerSecond * Mathf.Deg2Rad;
        var spin = new ParticleSystem.MinMaxCurve(-radians, radians);
        var rotation = ps.rotationOverLifetime;
        rotation.enabled = true;
        rotation.separateAxes = true;
        rotation.x = spin;
        rotation.y = spin;
        rotation.z = spin;
    }

    static void Stretch(ParticleSystem ps)
    {
        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = 0.05f;
        renderer.lengthScale = 2f;
    }
}
