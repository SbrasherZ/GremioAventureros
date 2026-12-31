using AdventurersGuild.Core;
using UnityEngine;

// An arrow or a magic bolt in flight: the player's (hits enemies) or a goblin archer's (hits the player). Moved by code,
// no physics; gone on a hit, on the floor, past the walls or after a few seconds.
public sealed class Projectile : MonoBehaviour
{
    const float Life = 4, ArrowSpeed = 32, BoltSpeed = 20, EnemyArrowSpeed = 17, Gravity = 2.5f, HitRadius = 0.3f;
    const float HomingTurn = 360; // degrees per second a homing skill shot turns towards its mark
    const float DaggerSpin = 1080; // degrees per second a thrown dagger turns end over end
    const float HeavySkillBoltScale = 1.6f; // a heavy skill's spell (Precio de Sangre) reads bigger in flight

    ArenaBootstrap arena;
    Blow blow;
    ArenaEnemy owner;
    EnemyAttack attack;
    float damage, age, gravity, life = Life;
    // A skill's shot: its hit is the skill's, gone at its first enemy; it may curve onto a mark.
    System.Action<ArenaEnemy, Vector3> onHit;
    ArenaEnemy homing;
    Vector3 velocity;
    bool fromPlayer, pierce, shot; // shot: the player's arrow or bolt (not a spell), for Distancia Justa
    Vector3 start;
    ArenaEnemy pierced; // the first one a piercing shot went through
    ArenaEnemy foe;     // a duelist's, companion's or companion-aimed shot: hits only foe, never the player
    bool duel, ally;
    // Its look (CombatFx.DressShot): a spell's element (None: pure mana), whether it is an arrow or a blade, a dagger's spin,
    // a lightning bolt's zigzag.
    Element element;
    Element spellElement; // an enemy spell's damage element, taken when it leaves (its caster may be gone when it lands)
    Color? tint;
    bool solid, spin;
    LineRenderer crackle;

    // pierce: a charged arrow or bolt (CombatRules.Pierces) goes through its first target and hits one more behind, for less.
    public static void Fire(ArenaBootstrap arena, Vector3 from, Vector3 dir, Blow blow, bool arrow, bool pierce = false, Color? tint = null)
    {
        float speedFactor = arena && arena.Player && arena.Player.Passives != null ? arena.Player.Passives.ArrowSpeedFactor : 1f;
        float speed = (arrow ? ArrowSpeed * (blow.Heavy ? 1.3f : 1) : BoltSpeed) * speedFactor;
        var p = Make(arena, from, dir * speed, arrow, element: blow.Element, tint: tint);
        p.fromPlayer = true;
        p.blow = blow;
        p.pierce = pierce;
        p.shot = arrow;
        p.start = from;
        p.gravity = arrow ? Gravity : 0;
        if (!arrow && blow.Heavy) p.transform.localScale *= 1.8f;
        if (blow.Area > 0) p.transform.localScale *= 1.5f; // a spell that bursts reads bigger in flight
    }

    // A skill's shot (ArenaPlayer.FireSkillShot): straight, no drop, gone past range metres or at its first hit;
    // onHit(enemy, origin) lands the skill's hit; homing: the mark it curves onto while that lives.
    public static void FireSkill(ArenaBootstrap arena, Vector3 from, Vector3 dir, Blow blow, float range, System.Action<ArenaEnemy, Vector3> onHit,
        ArenaEnemy homing, bool arrow = true, bool dagger = false)
    {
        float speedFactor = !dagger && arena && arena.Player && arena.Player.Passives != null ? arena.Player.Passives.ArrowSpeedFactor : 1f;
        float speed = (arrow ? ArrowSpeed : BoltSpeed) * speedFactor;
        var p = Make(arena, from, dir * speed, arrow, dagger, blow.Element);
        p.fromPlayer = true;
        p.blow = blow;
        p.onHit = onHit;
        p.homing = homing;
        p.life = range / speed;
        if (!arrow && blow.Heavy) p.transform.localScale *= HeavySkillBoltScale;
    }

    public static void Fire(ArenaBootstrap arena, ArenaEnemy owner, EnemyAttack a, float damage, Vector3 from, Vector3 target)
    {
        // Aimed with the drop in mind, so it arrives where the player stood.
        var d = target - from;
        float time = Mathf.Max(0.01f, d.magnitude / EnemyArrowSpeed);
        var v = d / time + Vector3.up * (0.5f * Gravity * time);
        bool bolt = owner.Spec.Duelist is { Caster: true } || owner.Spec.Weapon == GoblinWeapon.Focus || a is { Spell: true };
        var recipeElement = a?.Recipe != null ? a.Recipe.Element : Element.None;
        Color? boltTint = bolt && recipeElement == Element.None && owner.Spec.Element == Element.None
            && owner.Spec.Duelist?.Class == AdventurerClass.Healer ? CombatFx.HealTint : (Color?)null;
        var p = Make(arena, from, v, !bolt, element: recipeElement, tint: boltTint);
        p.owner = owner;
        p.foe = owner.Foe;
        p.duel = owner.Dueling;
        p.ally = owner.Ally;
        p.attack = a;
        p.spellElement = owner.Spec.ElementOf(a);
        p.damage = damage;
        p.gravity = Gravity;
    }

    // One model of each kind per scene, switched off; every shot is a copy that shares its meshes. A model owns them (OwnedMeshes)
    // and a copy owns none, so a shot that ends frees nothing the next one needs.
    static readonly System.Collections.Generic.Dictionary<(bool arrow, bool dagger, Element element, Color? tint), GameObject> Models =
        new System.Collections.Generic.Dictionary<(bool, bool, Element, Color?), GameObject>();

    static GameObject Model(bool arrow, bool dagger, Element element, Color? tint)
    {
        var key = arrow || dagger ? (arrow, dagger, Element.None, (Color?)null) : (arrow, dagger, element, tint); // only a spell's ball takes a colour
        if (Models.TryGetValue(key, out var made) && made) return made;
        var k = new FurnitureKit(0, null);
        if (dagger)
        {
            k.Box(Furniture.Plain(new Color(0.75f, 0.78f, 0.82f), 0.9f, 0.7f), new Vector3(0, 0, 0.12f), new Vector3(0.012f, 0.03f, 0.28f));
            k.Box(Furniture.Plain(new Color(0.35f, 0.28f, 0.2f), 0.4f, 0.4f), Vector3.zero, new Vector3(0.02f, 0.09f, 0.025f));
            k.Box(Furniture.Plain(new Color(0.28f, 0.18f, 0.12f)), new Vector3(0, 0, -0.09f), new Vector3(0.02f, 0.025f, 0.14f));
        }
        else if (arrow)
        {
            k.Rod(Furniture.Plain(new Color(0.55f, 0.4f, 0.24f)), new Vector3(0, 0, -0.35f), new Vector3(0, 0, 0.35f), 0.006f);
            k.Box(Furniture.Plain(new Color(0.5f, 0.5f, 0.52f), 0.8f, 0.6f), new Vector3(0, 0, 0.37f), new Vector3(0.018f, 0.004f, 0.05f));
            for (int i = 0; i < 2; i++) k.Box(Furniture.Plain(new Color(0.85f, 0.85f, 0.8f)), new Vector3(0, 0, -0.3f), i == 0 ? new Vector3(0.002f, 0.035f, 0.08f) : new Vector3(0.035f, 0.002f, 0.08f));
        }
        else k.Ball(Furniture.Glow(element == Element.None && tint.HasValue ? tint.Value : CombatFx.SpellColor(element), 4), Vector3.zero, CombatFx.ShotCore(element));
        made = k.Build(dagger ? "Daga" : arrow ? "Flecha" : "Proyectil");
        made.SetActive(false);
        return Models[key] = made;
    }

    static Projectile Make(ArenaBootstrap arena, Vector3 from, Vector3 velocity, bool arrow, bool dagger = false, Element element = Element.None, Color? tint = null)
    {
        var model = Model(arrow, dagger, element, tint);
        var go = Instantiate(model);
        go.name = model.name;
        go.SetActive(true);
        var p = go.AddComponent<Projectile>();
        p.arena = arena;
        p.velocity = velocity;
        go.transform.SetPositionAndRotation(from, Quaternion.LookRotation(velocity));
        p.element = element;
        p.tint = tint;
        p.solid = arrow || dagger;
        p.spin = dagger;
        if (arena && arena.Fx) p.crackle = arena.Fx.DressShot(go.transform, arrow && !dagger, dagger, element, from, velocity.normalized, tint);
        return p;
    }

    // The burst where it ends on a body.
    void Impact(Vector3 at)
    {
        if (arena && arena.Fx) arena.Fx.ShotImpact(at, velocity, solid, element, tint);
    }

    void Update()
    {
        if (!arena) { Destroy(gameObject); return; }
        float dt = Time.deltaTime;
        age += dt;
        var from = transform.position;
        velocity += Vector3.down * gravity * dt;
        if (homing && homing.Alive) velocity = Vector3.RotateTowards(velocity, homing.Center - from, HomingTurn * Mathf.Deg2Rad * dt, 0);
        var to = from + velocity * dt;
        transform.SetPositionAndRotation(to, spin ? Quaternion.LookRotation(velocity) * Quaternion.Euler(age * DaggerSpin, 0, 0) : Quaternion.LookRotation(velocity));
        if (crackle) CombatFx.Crackle(crackle);
        if (fromPlayer)
        {
            // No copy: a kill may spawn more (a slime splits), but every hit returns before the loop goes on.
            for (int i = 0; i < arena.Enemies.Count; i++)
            {
                var e = arena.Enemies[i];
                if (!e || !e.Alive || e.Ally || e == pierced) continue;
                if (Distance(e.Center, from, to) > e.Radius + HitRadius && Distance(e.transform.position + Vector3.up * 0.25f, from, to) > e.Radius + HitRadius) continue;
                if (onHit != null)
                {
                    arena.Fx.HitStop(CombatTuning.HitStopLight);
                    Impact(to);
                    onHit(e, from - velocity.normalized * 2);
                    Destroy(gameObject);
                    return;
                }
                var b = pierced ? CombatRules.Pierced(blow) : blow;
                if (shot) b = b.Times(arena.Player.Passives.RangeFactor(Vector3.Distance(start, e.Center))); // Distancia Justa
                if (e.TakeBlow(b, from - velocity.normalized * 2, true, pierce: pierce) && arena.Player)
                    arena.Player.CombatAlert.RecordCombat(Time.timeAsDouble);
                Impact(to);
                if (blow.Area > 0) Burst(e, to, from - velocity.normalized * 2);
                arena.Fx.HitStop(CombatTuning.HitStopLight);
                if (pierce && !pierced) { pierced = e; return; } // on through it, for one more
                Destroy(gameObject);
                return;
            }
        }
        else if (duel || ally || foe)
        {
            if (foe && foe.Alive && Mathf.Min(Distance(foe.Center, from, to), Distance(foe.transform.position + Vector3.up * 0.25f, from, to)) < foe.Radius + HitRadius)
            {
                if (foe.TakeBlow(ArenaEnemy.BlowOf(attack, damage, owner ? owner.CritMultiplier : StatTuning.CritMultBase, spellElement), from - velocity.normalized * 2, true, by: owner) && attack != null)
                {
                    if (attack.Drain > 0f && owner && owner.Alive && foe.LastDamageTaken > 0f)
                    {
                        float healed = owner.Heal(SkillRules.DrainHeal(foe.LastDamageTaken, attack.Drain));
                        if (healed > 0f) arena.Healed(owner, healed);
                    }
                    if (foe.Alive)
                    {
                        if (attack.Inflicts is Status st) foe.Afflict(st);
                        if (attack.Slow > 0f) foe.Slowed(attack.Slow);
                    }
                }
                Impact(to);
                Destroy(gameObject);
                return;
            }
        }
        else if (arena.Player && arena.Player.Alive && !(arena.Spectate && arena.ActiveOuting != null))
        {
            var body = arena.Player.transform.position;
            // The player as a vertical segment from the knees to the head.
            if (Mathf.Min(Distance(body + Vector3.up * 0.6f, from, to), Distance(body - Vector3.up * 0.4f, from, to), Distance(body, from, to)) < ArenaPlayer.Radius + 0.1f)
            {
                arena.Player.ReceiveAttack(owner, attack, damage, true, from, spellElement);
                Impact(to);
                Destroy(gameObject);
                return;
            }
        }
        if (age > life || to.y < arena.GroundY(to.x, to.z) || !arena.Inside(to, -0.5f)
            || (arena.Cave != null && !arena.HasClearSight(from, to))) Destroy(gameObject);
    }

    // A grimoire's spell bursts where it lands: everyone else within its area takes a share (a copy of the list: a kill may spawn more).
    void Burst(ArenaEnemy hit, Vector3 at, Vector3 origin)
    {
        arena.Fx.AreaBurst(at, blow.Area);
        foreach (var e in new System.Collections.Generic.List<ArenaEnemy>(arena.Enemies))
        {
            if (!e || e == hit || !e.Alive || e.Ally) continue;
            var d = e.transform.position - at;
            d.y = 0;
            if (d.magnitude - e.Radius <= blow.Area && arena.HasClearSight(at, e.transform.position)) e.TakeBlow(blow.Splash, origin, true);
        }
    }

    static float Distance(Vector3 p, Vector3 a, Vector3 b)
    {
        var ab = b - a;
        float t = ab.sqrMagnitude > 1e-8f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0;
        return Vector3.Distance(p, a + ab * t);
    }
}
