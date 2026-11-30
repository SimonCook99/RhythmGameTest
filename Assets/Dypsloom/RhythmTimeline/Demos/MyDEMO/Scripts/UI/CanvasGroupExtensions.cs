using UnityEngine;

//metodi di estensione per CanvasGroup: si chiamano come se fossero metodi del CanvasGroup stesso
//es. pausePanelCanvasGroup.Hide(); oppure pausePanelCanvasGroup.SetVisible(true);
//mostrano o nascondono un pannello senza disattivarlo, così continua ad ascoltare gli eventi
public static class CanvasGroupExtensions{

    public static void Show(this CanvasGroup group){
        group.SetVisible(true);
    }

    public static void Hide(this CanvasGroup group){
        group.SetVisible(false);
    }

    //unico punto in cui vengono impostate le tre proprietà: se un giorno si vuole aggiungere un fade, basta modificare qui
    public static void SetVisible(this CanvasGroup group, bool visible){
        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
    }
}
