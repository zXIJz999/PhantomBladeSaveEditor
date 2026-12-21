using System.ComponentModel;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using PbSaveEditor.Save;

namespace PbSaveEditor;

public sealed class CatRow
{
    public bool Pick { get; set; }
    public string Name { get; set; } = "";
    public int Amount { get; set; } = 1;
    public string Status { get; set; } = "";
    public string Group { get; set; } = "";
    public string Description { get; set; } = "";
    internal string Cat = "";
    internal string Id = "";
}

public sealed class OwnRow
{
    public bool Remove { get; set; }
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
    public long Amount { get; set; }
    public long Max { get; set; }
    internal string Cat = "";
    internal string Id = "";
}
