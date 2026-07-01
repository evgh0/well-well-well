using System;
using System.Collections.Generic;

public enum Quantity
{
    Resistance,
    Capacitance,
    Inductance,
    Current,
    Voltage,
    Power,
    Factor,
}

public enum ComponentType
{
    Resistor,
    Capacitor,
    Diode,
    LED,
    Button,
    Voltage_Source,
    Current_Source,
    Breadboard,
    Inductor,
    Jumper_Wire
}

[Serializable]
public class ComponentInputRowData
{
    public Quantity type;
    public string name;
    public float minValue;
    public float maxValue;
    public float value;
}
[Serializable]
public class ComponentData
{
    public ComponentType type;
    public ComponentInputRowData[] inputFields;
}

static class GameGlobalDefines
{
    private static readonly Dictionary<ComponentType, int> ComponentPinAmountMap = new()
    {
        [ComponentType.Resistor] = 2,
        [ComponentType.Capacitor] = 2,
        [ComponentType.Inductor] = 2,
        [ComponentType.Current_Source] = 2,
        [ComponentType.Voltage_Source] = 2,
        [ComponentType.Breadboard] = 999,
        [ComponentType.Jumper_Wire] = 999,
        [ComponentType.Diode] = 2,
        [ComponentType.LED] = 2,
        [ComponentType.Button] = 2,
    };

    private static readonly Dictionary<Quantity, string> QuantityUnitSymbolMap = new()
    {
        [Quantity.Resistance] = "Ω",
        [Quantity.Capacitance] = "F",
        [Quantity.Inductance] = "H",
        [Quantity.Current] = "A",
        [Quantity.Voltage] = "V",
        [Quantity.Power] = "W",
        [Quantity.Factor] = ""
    };

    private static readonly Dictionary<Quantity, string> QuantityUnitNameMap = new()
    {
        [Quantity.Resistance] = "Ohm",
        [Quantity.Capacitance] = "Farad",
        [Quantity.Inductance] = "Henry",
        [Quantity.Current] = "Ampere",
        [Quantity.Voltage] = "Volt",
        [Quantity.Power] = "Watt",
    };

    public static string ToUnitSymbol(this Quantity quantity) => QuantityUnitSymbolMap[quantity];
    public static string ToUnitName(this Quantity quantity) => QuantityUnitNameMap[quantity];
    public static int ToPinAmount(this ComponentType type) => ComponentPinAmountMap[type];


}
