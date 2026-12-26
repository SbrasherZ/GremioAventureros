using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Live 3D Isekai Guild Mascot roaming gently near the center of the hall.
// Press [E] near your mascot to pet it for +5 Bond, +4 Happiness, heart particles & chime SFX.
public partial class GuildBootstrap
{
    GameObject activePetGo;
    GuildPetKind spawnedPetKind = GuildPetKind.None;
    float lastPetTime = -999f;
    const float PetReach = 2.2f;

    void UpdateGuildPet(Keyboard k)
    {
        if (guild == null || showMainMenu || showCreator) return;

        if (guild.ActivePet != spawnedPetKind)
        {
            if (activePetGo) Destroy(activePetGo);
            activePetGo = null;
            spawnedPetKind = guild.ActivePet;
            if (spawnedPetKind != GuildPetKind.None)
            {
                string fbx = spawnedPetKind switch
                {
                    GuildPetKind.TavernDog => "Modelos/Gremio/MascotaPerro_v0",
                    GuildPetKind.GuildCat => "Modelos/Gremio/MascotaGato_v0",
                    GuildPetKind.WolfPup => "Modelos/Gremio/MascotaLobo_v0",
                    GuildPetKind.ForestFox => "Modelos/Gremio/MascotaZorroComun_v0",
                    GuildPetKind.AzureSlime => "Modelos/Gremio/MascotaSlime_v0",
                    GuildPetKind.EmberFox => "Modelos/Gremio/MascotaZorro_v0",
                    GuildPetKind.ArcaneOwl => "Modelos/Gremio/MascotaBuho_v0",
                    GuildPetKind.GriffinChick => "Modelos/Gremio/MascotaGrifo_v0",
                    _ => "Modelos/Gremio/MascotaDragon_v0",
                };
                activePetGo = BlenderPropLoader.Instantiate(fbx, $"GuildMascot_{spawnedPetKind}");
                if (!activePetGo)
                {
                    activePetGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Destroy(activePetGo.GetComponent<Collider>());
                    activePetGo.transform.localScale = Vector3.one * 0.55f;
                }
                activePetGo.transform.position = new Vector3(1.6f, 0.05f, 1.2f);

                // Soft rarity-colored aura glow for Rare+ fantastical mascots.
                var spec = GuildPetRules.SpecOf(spawnedPetKind);
                if (spec != null && spec.Tier >= Rarity.Rare)
                {
                    var lg = new GameObject("PetAuraGlow");
                    lg.transform.SetParent(activePetGo.transform, false);
                    lg.transform.localPosition = new Vector3(0f, 0.35f, 0f);
                    var light = lg.AddComponent<Light>();
                    light.type = LightType.Point;
                    light.range = 3.2f;
                    light.intensity = spec.Tier >= Rarity.Legendary ? 1.5f : 0.9f;
                    light.shadows = LightShadows.None;
                    light.color = spec.Tier switch
                    {
                        Rarity.Rare => new Color(0.30f, 0.70f, 1.0f),
                        Rarity.Epic => new Color(0.76f, 0.40f, 1.0f),
                        Rarity.Legendary => new Color(1.0f, 0.76f, 0.20f),
                        _ => new Color(1.0f, 0.30f, 0.42f),
                    };
                }
            }
        }

        if (!activePetGo) return;

        // Cute gentle bobbing & slow figure-eight stroll.
        float t = Time.time;
        bool hovers = spawnedPetKind is GuildPetKind.ArcaneOwl or GuildPetKind.GriffinChick or GuildPetKind.BabyDragon;
        float baseY = hovers ? 0.85f : 0.05f;
        float bob = Mathf.Abs(Mathf.Sin(t * 2.8f)) * (spawnedPetKind == GuildPetKind.AzureSlime ? 0.22f : 0.09f);
        float px = 1.6f + Mathf.Sin(t * 0.28f) * 1.4f;
        float pz = 1.0f + Mathf.Sin(t * 0.56f) * 0.8f;
        Vector3 next = new Vector3(px, baseY + bob, pz);
        Vector3 dir = next - activePetGo.transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.0001f)
            activePetGo.transform.rotation = Quaternion.Slerp(activePetGo.transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 4f);
        activePetGo.transform.position = next;

        if (k != null && !building && !showPause && !showStorageMenu && !showAltarMenu && !showMannequinMenu
            && k.eKey.wasPressedThisFrame && IsNearGuildPet())
        {
            if (GuildPetRules.TryPet(guild, Time.unscaledTime, ref lastPetTime))
            {
                CombatFx.PetHeartBurst(activePetGo.transform.position + Vector3.up * 0.45f);
                GuildSfx.PlayGachaChime(GuildPetRules.SpecOf(guild.ActivePet)?.Tier ?? Rarity.Uncommon);
                var spec = GuildPetRules.SpecOf(guild.ActivePet);
                Log(Loc.T($"¡Acariciaste a {spec?.NameEs}! Vínculo {guild.PetBond}/100 (+4 Felicidad)",
                          $"Petted {spec?.NameEn}! Bond {guild.PetBond}/100 (+4 Happiness)"));
                Save();
            }
            else
            {
                float wait = Mathf.Max(1f, GuildPetRules.PetCooldownSeconds - (Time.unscaledTime - lastPetTime));
                Log(Loc.T($"Tu mascota está feliz. Puedes volver a acariciarla en {wait:0}s.",
                          $"Your mascot is happy. Pet again in {wait:0}s."));
            }
        }
    }

    bool IsNearGuildPet()
    {
        if (!activePetGo || !player) return false;
        Vector3 d = player.transform.position - activePetGo.transform.position;
        return (d.x * d.x + d.z * d.z) <= PetReach * PetReach;
    }

    void DrawPetPrompt()
    {
        if (showMainMenu || showCreator || showPause || !IsNearGuildPet()) return;
        float s = UiTheme.Scale;
        var box = new Rect((Screen.width - 260f * s) * 0.5f, Screen.height * 0.70f, 260f * s, 32f * s);
        GUI.Box(box, GUIContent.none, UiTheme.Window);
        GUI.Label(box, Loc.T($"[E] Acariciar mascota (Vínculo {guild.PetBond}/100)", $"[E] Pet mascot (Bond {guild.PetBond}/100)"), UiTheme.WindowSmall);
    }
}