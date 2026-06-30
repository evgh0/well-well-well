using System;
using Project.Scripts.Terminal;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

public class ComponentList : MonoBehaviour
{
    private VisualElement root;
    [SerializeField] private ComponentData[] components;
    [SerializeField] private VisualTreeAsset foldoutTemplate;
    [SerializeField] private VisualTreeAsset inputRowTemplate;
    [SerializeField] private VisualTreeAsset createButtonTemplate;
    [SerializeField] private InputActionProperty thumbstick;
    [SerializeField] private float thumbstickDeadzoneRadius;
    [SerializeField] private float thumbstickTriggerRadius;
    [SerializeField] private Color highlighting;
    [SerializeField] private GameObject nearFarInteractor;

    // define rich text highlighting pre-/suffix
    private string highlightPre;
    private string highlightPost = "</color>";

    // thumbstick entered deadzone
    private bool thumbstickReset = true;
    private int sliderIndex = 2; // 10^0 position
    
    private ListView list;
    private Label activeValueLabel = null; // label that displays the current value of the selected slider

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void OnEnable()
    {
        // set the color of highlighting;
        highlightPre = $"<color=#{ColorUtility.ToHtmlStringRGB(highlighting)}>";

        thumbstick.action.Enable(); // enable thumbstick for reading

        // Get the root elements of the component selection UI
        root = GetComponent<UIDocument>().rootVisualElement;
        list = root.Q<ListView>();

        // tell listView where the data is from
        list.itemsSource = components;
        list.selectionType = SelectionType.Single;

        // listView creates foldout for eveery conponent
        list.makeItem = () => foldoutTemplate.Instantiate();


        list.bindItem = (VisualElement element, int index) =>
        {

            // get current components values to be inputed by the user
            ComponentData data = components[index];

            // Get VisualElements from Foldout Template
            Foldout foldout = element.Q<Foldout>("FoldoutTemplate");
            VisualElement container = element.Q<VisualElement>("RowContainer");
            VisualElement createButtonContainer = createButtonTemplate.Instantiate();
            Button createButton = createButtonContainer.Q<Button>();

            // Button Setup
            if (createButton != null)
            {
                // register button clicked event
                createButton.clickable = null;
                createButton.clicked += () =>
                {
                    string values = "";
                    foreach (ComponentInputRowData rowData in data.inputFields)
                    {
                        values += $"{rowData.name}: {rowData.value}{GameGlobalDefines.ToUnitSymbol(rowData.type)}, ";
                    }

                    if (data.type == ComponentType.Resistor)
                    {
                        var interactionController = nearFarInteractor.GetComponent<TerminalInteractionController>();
                        interactionController.setSelectionResistor(); 
                    }
                    
                    Debug.Log($"create-button for {data.type.ToString()} was clicked: {values}");
                };
            }

            // Foldout Setup
            if (foldout != null)
            {
                foldout.text = data.type.ToString().Replace("_", " ").ToUpper(); // insert name of component
                foldout.value = false; // foldout is closed by default
            }

            if (container != null)
            {
                container.Clear();
                foreach(ComponentInputRowData rowData in data.inputFields)
                {
                    VisualElement row = inputRowTemplate.Instantiate(); // instanciate template for value input

                    string symbol =     GameGlobalDefines.ToUnitSymbol(rowData.type); // get current values Symbol

                    // get VisualElements from Template
                    Label valueNameLabel = row.Q<Label>("ValueNameLabel");
                    Label currentValueLabel = row.Q<Label>("CurrentValueLabel");
                    Label minMaxValueLabel = row.Q<Label>("MinMaxValueLabel");
                    SliderInt valueSlider = row.Q<SliderInt>("ValueSlider");

                    if (valueNameLabel != null)
                    {
                        valueNameLabel.text = rowData.name; // insert name of value
                    }

                    if (minMaxValueLabel != null)
                    {
                        minMaxValueLabel.text = $"{rowData.minValue} - {rowData.maxValue}{symbol}"; // display min/max at the end of the row
                    }

                    if (valueSlider != null && currentValueLabel != null)
                    {
                        
                        currentValueLabel.enableRichText = true; // rich text required for highhighting
                        currentValueLabel.text = $"00{highlightPre}0{highlightPost}.000{symbol}"; // set initial value to 0

                        // always allow for one digit to change, therefore 0-9
                        valueSlider.lowValue = 0;
                        valueSlider.highValue = 9;

                        valueSlider.RegisterValueChangedCallback(evt =>
                        {
                            string valueString = rowData.value.ToString("000.000", System.Globalization.CultureInfo.InvariantCulture); // format value to string 000.000
                            valueString = valueString.Remove(sliderIndex, 1).Insert(sliderIndex, evt.newValue.ToString()); // replace digit at currently selected position
                            rowData.value = float.Parse(valueString); // convert to float again
                            valueString = UpdateHighlightPosition(valueString, sliderIndex); // set corrent highlighting
                            currentValueLabel.text = valueString + symbol; // update label text

                            activeValueLabel = currentValueLabel; // set active Label to allow for digit switch on this 
                        });
                    }

                    container.Add(row); // add current input row
                }
                container.Add(createButtonContainer); // last element always is the button to create the component
            }
        };
    }

    private void ModifyThumbstickPower(Label label, int direction)
    {
        sliderIndex = Math.Clamp(sliderIndex + direction, 0, 6); // ensure position not leaving the 000.000 format
        if (sliderIndex == 3) sliderIndex += direction; // when position is at the "." do an extra step
        label.text = UpdateHighlightPosition(label.text, sliderIndex);
    }

    private string UpdateHighlightPosition(string text, int position)
    {
        text = text.Replace(highlightPost, "").Replace(highlightPre, ""); // remove previous highlighting
        text = text.Insert(position + 1, highlightPost); // first suffix to not change position
        text = text.Insert(position, highlightPre); // add highling prefix
        return text;
    }



    // Update is called once per frame
    void Update()
    {
        // check if a slider has been used
        if (activeValueLabel != null)
        {
            // get current thumbstick x location
            float stickX = thumbstick.action.ReadValue<Vector2>()[0];
            // check if thumbstick in trigger area
            if (thumbstickReset && Mathf.Abs(stickX) > thumbstickTriggerRadius)
            {
                ModifyThumbstickPower(activeValueLabel, Math.Sign(stickX));
                thumbstickReset = false; // pause new triggers until deadzone was entered
            }
            thumbstickReset |= Mathf.Abs(stickX) < thumbstickDeadzoneRadius; // allow new change after thumbstick entered deadzone
        }
    }
}
