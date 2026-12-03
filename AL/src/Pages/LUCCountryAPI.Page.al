page 50117 "LUC Country API"
{
    PageType = API;
    Caption = 'country';
    APIPublisher = 'luc';
    APIGroup = 'registration';
    APIVersion = 'v1.0';
    EntityName = 'country';
    EntitySetName = 'countries';
    SourceTable = "Country/Region";
    ODataKeyFields = SystemId;
    Editable = false;
    InsertAllowed = false;
    ModifyAllowed = false;
    DeleteAllowed = false;
    Extensible = false;

    layout
    {
        area(Content)
        {
            repeater(Countries)
            {
                field(id; Rec.SystemId) { }
                field(code; Rec.Code) { }
                field(name; Rec.Name) { }
            }
        }
    }
}