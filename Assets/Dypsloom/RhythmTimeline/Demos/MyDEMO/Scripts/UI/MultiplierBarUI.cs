using System;
using System.Collections.Generic;
using DTT.UI.ProceduralUI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MultiplierBarUI : MonoBehaviour{

    [SerializeField] private GameObject multiplierFillbar;
    [SerializeField] private TextMeshProUGUI multiplierText;
    [SerializeField] private List<Color> multiplierColors;

    [SerializeField] private Color euphoriaColor;

    [SerializeField] private ParticleSystem particles;
    private ParticleSystem.MainModule particlesMain;

    private RoundedImage fillbarImage;


    
    //inizio codice AI
    [SerializeField] private Image glow;
    [SerializeField] private RectTransform shine;
    private float intensity, glowAlpha;

    private void SetEffects(Color color, float newIntensity){
        glow.color = color;
        intensity = newIntensity;
    }

    private void Update(){
        //alone che pulsa
        glowAlpha = Mathf.MoveTowards(glowAlpha, intensity, Time.deltaTime * 4f);
        glow.canvasRenderer.SetAlpha(glowAlpha * Mathf.Lerp(0.5f, 0.9f, 0.5f + 0.5f * Mathf.Sin(Time.time * 5f)));

        //riflesso che attraversa la barra, solo ai livelli massimi
        bool showShine = intensity >= 1f;
        if(shine.gameObject.activeSelf != showShine) shine.gameObject.SetActive(showShine);
        if(showShine) shine.anchoredPosition = new Vector2(Mathf.Lerp(-120f, 120f, Mathf.Repeat(Time.time, 1.8f) / 0.8f), 0f);
    }
    //fine codice AI


    private void Awake(){
        fillbarImage = multiplierFillbar.GetComponent<RoundedImage>();

        particles.Stop();
        particlesMain = particles.main;

    }

    private void Start(){
        GameloopManager.Instance.OnMultiplierChanged += UpdateMultiplierUI;
    }

    private void OnDestroy(){
        //durante il cambio scena GameloopManager può essere già stato distrutto (e la sua Instance azzerata)
        if(GameloopManager.Instance != null){
            GameloopManager.Instance.OnMultiplierChanged -= UpdateMultiplierUI;
        }
    }

    private void UpdateMultiplierUI(object sender, EventArgs e){
        float multiplier = GameloopManager.Instance.GetScoreManager().GetMultiplier();

        switch(multiplier){
            case 1:
                particles.Stop();
                SetMultiplierBarUI(0, 0.0f, "");
                break;
            case 2:
                particles.Stop();
                //per i moltiplicatori di X2, X4 e X6, il fillamount si comporta diversamente in base al sè l'euphoria è attiva o meno.
                if(GetEuphoriaActive())
                    SetMultiplierBarEuphoriaUI(0.0f, "X2");
                else
                    SetMultiplierBarUI(1, 0.33f, "X2");
                break;

            case 3:
                particles.Stop();
                SetMultiplierBarUI(2, 0.66f, "X3");
                break;
            case 4:
                particles.Stop();
                if(GetEuphoriaActive())
                    SetMultiplierBarEuphoriaUI(0.33f, "X4");
                else
                    SetMultiplierBarUI(3, 1.0f, "X4");
                break;

            case 5:
                particles.Play();
                SetMultiplierBarUI(4, 1.0f, "X5");
                break;
            case 6:

                

                if(GetEuphoriaActive()){
                    particles.Stop();
                    SetMultiplierBarEuphoriaUI(0.66f, "X6");
                }else{
                    particles.Play();
                    SetMultiplierBarUI(5, 1.0f, "X6");
                }
                break;

            case 8:

                particles.Play();

                particlesMain.simulationSpeed = 1.5f;
                //dal X8 in poi ci si può arrivare solo con l'euphoria attiva quindi il colore della barra sarà sempre quello
                SetMultiplierBarEuphoriaUI(1.0f, "X8");
                
                //SetMultiplierBarUI(5, 1.0f, "X8");
                break;
            case 10:

                particles.Play();
                particlesMain.simulationSpeed = 1.75f;
                SetMultiplierBarEuphoriaUI(1.0f, "X10");
                //SetMultiplierBarUI(5, 1.0f, "X10");
                break;
            case 12:
                particles.Play();
                particlesMain.simulationSpeed = 2.0f;
                SetMultiplierBarEuphoriaUI(1.0f, "X12");
                //SetMultiplierBarUI(5, 1.0f, "X12");
                break;
        }
    }

    private void SetMultiplierBarUI(int colorIndex, float fillAmount, string multiplierString){
        fillbarImage.color = multiplierColors[colorIndex];
        multiplierText.color = multiplierColors[colorIndex];
        multiplierText.text = multiplierString;
        particlesMain.startColor = multiplierColors[colorIndex];
        particlesMain.simulationSpeed = 1f; // reset velocità dopo euphoria
        fillbarImage.fillAmount = fillAmount;

        SetEffects(multiplierColors[colorIndex], colorIndex == 5 ? 1f : colorIndex == 4 ? 0.6f : 0f);
    }

    private void SetMultiplierBarEuphoriaUI(float fillAmount, string multiplierString){
        fillbarImage.color = euphoriaColor;
        multiplierText.color = euphoriaColor;
        multiplierText.text = multiplierString;
        particlesMain.startColor = euphoriaColor;
        fillbarImage.fillAmount = fillAmount;

        SetEffects(euphoriaColor, fillAmount >= 1f ? 1f : 0.5f);
    }

    private bool GetEuphoriaActive(){
        return GameloopManager.Instance.GetEuphoriaActive();
    }
}
