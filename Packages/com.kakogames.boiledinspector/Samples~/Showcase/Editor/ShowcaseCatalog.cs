using System;

namespace BoiledInspector.Samples.Editor
{

    public static class ShowcaseCatalog
    {
        public static readonly (Type Type, string Title)[] Pages =
        {
            (typeof(LabelsAndDecorationPage), "01 Labels and decoration"),
            (typeof(ConditionsPage), "02 Conditions"),
            (typeof(ValuesPage), "03 Values"),
            (typeof(DrawersPage), "04 Drawers"),
            (typeof(GroupsPage), "05 Groups"),
            (typeof(ListsPage), "06 Lists"),
            (typeof(TablesPage), "07 Tables"),
            (typeof(ButtonsPage), "08 Buttons and callbacks"),
            (typeof(ExpressionsPage), "09 Expressions"),
            (typeof(ReferencesPage), "10 References"),
            (typeof(ExtensionPage), "11 Extending"),
            (typeof(SerializationPage), "12 Serialization"),
        };
    }
}
