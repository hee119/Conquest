using System.Collections.Generic;
using UnityEngine;

public class OptionEvent : MonoBehaviour
{
    [SerializeField]
    private List<OptionSelect> options = new List<OptionSelect>();

    private void OnEnable()
    {
        foreach (OptionSelect option in options)
        {
            if (!option.isInit)
            {
                OptionSelect(option);
                return;
            }
        }

        foreach (OptionSelect option in options)
            option.SelectCancel();
    }

    public void OptionSelect(OptionSelect optionSelect)
    {
        foreach (OptionSelect option in options)
        {
            if (option != optionSelect)
            {
                option.SelectCancel();
            }
        }

        optionSelect.SelectConfirmed();
    }
}
