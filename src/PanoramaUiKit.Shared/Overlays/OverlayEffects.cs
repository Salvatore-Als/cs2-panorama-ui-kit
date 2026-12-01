// Written by tools/overlay_fx.py from its EFFECTS list. Do not edit: edit the list and run it.
namespace PanoramaUiKit.Shared.Overlays;

/// <summary>
/// The full-screen effects the bundled overlay stylesheet has a rule for: <c>fx-&lt;name&gt;</c> on <c>ov_fx</c>
/// (<see cref="IOverlayService.Show"/>). A custom layout can add its own names.
/// </summary>
public static class OverlayEffects
{
    /// <summary>Gelé : givre blanc-bleu qui entre par les bords et les coins, paillettes de glace qui scintillent.</summary>
    public const string Freeze = "freeze";

    /// <summary>En feu : chaleur orange qui monte du bas, bords qui vacillent, braises.</summary>
    public const string Burn = "burn";

    /// <summary>Empoisonné : lueur vert acide sur les bords qui pulse lentement, bulles qui montent.</summary>
    public const string Poison = "poison";

    /// <summary>Zombie : lueur verdâtre sur les bords, griffures rouges à droite, battement rouge lent.</summary>
    public const string Zombie = "zombie";

    /// <summary>Blessé : lueur rouge sur les bords et liseré qui battent comme un cœur.</summary>
    public const string Hurt = "hurt";

    /// <summary>Hors zone, tempête radioactive : poussière rouge chassée par le vent sur tout l'écran, grésillement rouge.</summary>
    public const string Zone = "zone";

    /// <summary>Électrocuté : arcs électriques qui partent des bords, liseré bleu qui grésille, flashs brefs.</summary>
    public const string Shock = "shock";

    /// <summary>Aveuglé : écran blanc qui s'efface en 3 s. Un cycle de 30 s : au-delà, le flash revient.</summary>
    public const string Flashbang = "flashbang";

    /// <summary>Sonné : éclair blanc bref, puis voile blanc qui palpite et monde flou.</summary>
    public const string Stun = "stun";

    /// <summary>À terre : moniteur cardiaque en bas au centre, le tracé passe à chaque battement ; lueur rouge qui bat.</summary>
    public const string Knocked = "knocked";

    /// <summary>Soin : halo vert doux qui respire, particules qui montent.</summary>
    public const string Heal = "heal";

    /// <summary>Bouclier : liseré bleu net et lueur bleue sur les bords.</summary>
    public const string Shield = "shield";

    /// <summary>Adrénaline : liseré doré qui bat vite, chaleur sur les bords.</summary>
    public const string Adrenaline = "adrenaline";

    /// <summary>Fumée : voile gris clair, nappes plus denses qui gonflent lentement.</summary>
    public const string Smoke = "smoke";

    /// <summary>Vision nocturne : monde éclairci en vert, lignes fines, lueur verte sur les bords.</summary>
    public const string Nightvision = "nightvision";

    /// <summary>Effet perso 1 : l'image panorama/images/custom_game/uikit/overlay/custom/custom_1.png (1920 x 1080, transparente autour de ce qu'elle montre) + custom_1_png.vtex, livrées par ton addon, sur tout l'écran. Rien tant qu'elle n'existe pas.</summary>
    public const string Custom1 = "custom1";

    /// <summary>Effet perso 2 : l'image panorama/images/custom_game/uikit/overlay/custom/custom_2.png (1920 x 1080, transparente autour de ce qu'elle montre) + custom_2_png.vtex, livrées par ton addon, sur tout l'écran. Rien tant qu'elle n'existe pas.</summary>
    public const string Custom2 = "custom2";

    /// <summary>Effet perso 3 : l'image panorama/images/custom_game/uikit/overlay/custom/custom_3.png (1920 x 1080, transparente autour de ce qu'elle montre) + custom_3_png.vtex, livrées par ton addon, sur tout l'écran. Rien tant qu'elle n'existe pas.</summary>
    public const string Custom3 = "custom3";

    /// <summary>Effet perso 4 : l'image panorama/images/custom_game/uikit/overlay/custom/custom_4.png (1920 x 1080, transparente autour de ce qu'elle montre) + custom_4_png.vtex, livrées par ton addon, sur tout l'écran. Rien tant qu'elle n'existe pas.</summary>
    public const string Custom4 = "custom4";

    /// <summary>Effet perso 5 : l'image panorama/images/custom_game/uikit/overlay/custom/custom_5.png (1920 x 1080, transparente autour de ce qu'elle montre) + custom_5_png.vtex, livrées par ton addon, sur tout l'écran. Rien tant qu'elle n'existe pas.</summary>
    public const string Custom5 = "custom5";

    /// <summary>Effet perso 6 : l'image panorama/images/custom_game/uikit/overlay/custom/custom_6.png (1920 x 1080, transparente autour de ce qu'elle montre) + custom_6_png.vtex, livrées par ton addon, sur tout l'écran. Rien tant qu'elle n'existe pas.</summary>
    public const string Custom6 = "custom6";

    /// <summary>Effet perso 7 : l'image panorama/images/custom_game/uikit/overlay/custom/custom_7.png (1920 x 1080, transparente autour de ce qu'elle montre) + custom_7_png.vtex, livrées par ton addon, sur tout l'écran. Rien tant qu'elle n'existe pas.</summary>
    public const string Custom7 = "custom7";

    /// <summary>Effet perso 8 : l'image panorama/images/custom_game/uikit/overlay/custom/custom_8.png (1920 x 1080, transparente autour de ce qu'elle montre) + custom_8_png.vtex, livrées par ton addon, sur tout l'écran. Rien tant qu'elle n'existe pas.</summary>
    public const string Custom8 = "custom8";

    /// <summary>Témoin : écran cyan uni, écrit dans uikit_overlay_fx.css. S'il ne s'affiche pas mais que debug1 oui, cette feuille ne charge pas.</summary>
    public const string Debug2 = "debug2";

    /// <summary>Témoin : écran magenta uni, écrit dans uikit_overlay.css (son jumeau <see cref="Debug2"/> est dans uikit_overlay_fx.css).</summary>
    public const string Debug1 = "debug1";

    /// <summary>Témoin : ov_fx lui-même en jaune, sans ses enfants, dans uikit_overlay.css.</summary>
    public const string Debug3 = "debug3";

    /// <summary>Témoin : la boîte des particules en vert (jamais masquée), dans uikit_overlay.css.</summary>
    public const string Debug4 = "debug4";

    /// <summary>Effet perso <paramref name="n"/> (1 à 8) : <c>custom&lt;n&gt;</c>, l'image <c>uikit/overlay/custom/custom_&lt;n&gt;.png</c> de ton addon.</summary>
    public static string Custom(int n) => $"custom{n}";

    /// <summary>The bundled looks, without the custom slots and the checks.</summary>
    public static readonly IReadOnlyList<string> All = [Freeze, Burn, Poison, Zombie, Hurt, Zone, Shock, Flashbang, Stun, Knocked, Heal, Shield, Adrenaline, Smoke, Nightvision];
}
