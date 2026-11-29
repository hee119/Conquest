using UnityEngine;
using UnityEngine.UI;

public class OptionSelect : MonoBehaviour
{
    [SerializeField]
    private OptionEvent optionEvent;
    
    [SerializeField]
    private Material outline;
    
    [SerializeField] 
    private GameObject targetOption;
    
    private Image optionImage;
    private Button tabButton;
    private Selectable.Transition tabTransition;
    
    public bool isSelected = false;
    
    public bool isInit = true;

    private void CacheGraphics()
    {
        if (tabButton != null)
            return;

        optionImage = GetComponent<Image>();
        tabButton = GetComponent<Button>();
        tabTransition = tabButton.transition;
    }

    public void SelectCancel()
    {
        CacheGraphics();
        isSelected = false;
        tabButton.transition = tabTransition;
        tabButton.interactable = true;
        optionImage.material = null;
        targetOption.SetActive(false);
    }

    public void SelectConfirmed()
    {
        CacheGraphics();
        isSelected = true;
        tabButton.transition = Selectable.Transition.None;
        tabButton.interactable = false;
        optionImage.CrossFadeColor(Color.white, 0f, true, true);
        optionImage.material = outline;
        Color color = optionImage.color;
        float alpha = 1f;
        color.a = alpha;
        optionImage.color = color;
        targetOption.SetActive(true);
    }

    public void OnClick()
    {
        if (!isSelected && optionEvent != null)
            optionEvent.OptionSelect(this);
    }
}
