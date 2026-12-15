using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UI_StatBar : MonoBehaviour
{
    protected Slider slider;
    protected RectTransform rectTransform;

    [Header("Bar Options")]
    [SerializeField] protected bool scaleBarLengthWithStats = true;
    [SerializeField] protected float widthScaleMultiplier = 1;
    [SerializeField] protected TMP_Text resourceAmountText;

    private int maxBarValue;
    private float currentBarValue;

    protected virtual void Awake()
    {
        slider = GetComponent<Slider>();
        rectTransform = GetComponent<RectTransform>();
        resourceAmountText = GetComponentInChildren<TMP_Text>(); // TODO this causes the boss name to say the health value
    }

    protected virtual void Start()
    {

    }

    public virtual void SetStat(float newValue)
    {
        slider.value = newValue;
        currentBarValue = newValue;
        // Set UI text for resource bar
        ChangeUIBarText();
    }

    public virtual void SetMaxStat(int maxValue)
    {
        slider.maxValue = maxValue;
        // KEEP SHOWING THE CURRENT VALUE. FILLING THE BAR HERE MADE THE HUD SHOW FULL MANA AND STAMINA AFTER LOADING A SAVE,
        // UNTIL THE VALUE CHANGED AGAIN (THE TEXT ALREADY SHOWED THE REAL VALUE). CODE THAT WANTS A FULL BAR SETS THE CURRENT VALUE TOO
        slider.value = currentBarValue;
        maxBarValue = maxValue;
        // Set UI text for resource bar
        ChangeUIBarText();

        if (scaleBarLengthWithStats)
        {
            rectTransform.sizeDelta = new Vector2(maxValue * widthScaleMultiplier, rectTransform.sizeDelta.y);

            // RESETS THE POSITION OF THE BARS BASED ON THEIR LAYOUT GROUP'S SETTINGS
            PlayerUIManager.instance.playerUIHudManager.RefreshHUI();
        }
    }

    private void ChangeUIBarText()
    {
        if (resourceAmountText == null) return;
        resourceAmountText.SetText(currentBarValue.ToString() + " / " + maxBarValue.ToString());
        /*if (valueToChange == "maxvalue")
        {
            resourceAmountText.SetText(newValue.ToString() + " / ");
        }
        if (valueToChange == "currentValue")
        {
            resourceAmountText.SetText(newValue.ToString() + " / " + maxBarValue);
        }*/
    }
}
