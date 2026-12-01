using UnityEngine;

//scelta del giocatore sugli effetti delle canzoni (spunta "VFX enabled" nel pannello della difficoltà), salvata nei PlayerPrefs.
//con VFX off, GameloopManager scollega le Signal Track del chart prima del Play: animazioni dei tasti e cambi di velocità non partono.
//la spunta compare solo su Normal e Hard: su Chill ed Easy la Signal Track del boss non è collegata, quindi gli effetti non ci sono comunque
public static class VfxSettings{

    private const string EnabledKey = "Vfx_Enabled";

    public static bool Enabled{
        get => PlayerPrefs.GetInt(EnabledKey, 1) == 1; //di default gli effetti sono attivi
        set{
            PlayerPrefs.SetInt(EnabledKey, value ? 1 : 0);
            PlayerPrefs.Save(); //salvo subito: nella build web la chiusura della scheda non garantisce il salvataggio
        }
    }
}
