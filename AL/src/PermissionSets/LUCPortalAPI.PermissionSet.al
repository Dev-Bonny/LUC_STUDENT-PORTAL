permissionset 50120 "LUC PORTAL API"
{
    Assignable = true;
    Caption = 'LUC Portal API';

    Permissions =
        page "LUC Student API" = X,
        page "LUC Programme API" = X,
        page "LUC Country API" = X,
        table "LUC Student" = X,
        table "LUC Programme" = X,
        table "LUC Student Setup" = X,
        table "Country/Region" = X,
        codeunit "No. Series - Setup" = X,
        tabledata "LUC Student" = RI,
        tabledata "LUC Programme" = R,
        tabledata "LUC Student Setup" = R,
        tabledata "Country/Region" = R,
        tabledata "No. Series" = R,
        tabledata "No. Series Line" = RM;
}