// Regenerates Report\Repres_ScheduleBalance_RepSummary.rpt and Report\Count_ScheduleBalance_Summary.rpt
// from Report\Repres_ScheduleBalance_Summary.rpt (keeps its logo/title/footer) using the Crystal RAS SDK.
// Each report is bound to the exact result columns of its own stored procedure:
//   RepSummary -> T_Rpt_Reprs_ScheduleBalance_RepWiseSummary_Proc  (grouped on RepName)
//   Count      -> T_Rpt_Reprs_ScheduleBalance_CountSummary_Proc    (grouped on CountName)
// If a procedure's output columns change, update RepSchema()/CountSchema() below and re-run.
// Not part of the app build. Compile with the .NET 4 csc.exe referencing the CrystalDecisions 13.0.4000 assemblies
// (Engine, Shared, ReportAppServer.ClientDoc/Controllers/ReportDefModel/DataDefModel/CommonObjectModel/DataSetConversion), then run:
//   GenerateSummaryReports.exe "<project>\Report\Repres_ScheduleBalance_Summary.rpt" "<project>\Report"
using System;
using System.Collections.Generic;
using System.Data;
using CrystalDecisions.CrystalReports.Engine;
using CrystalDecisions.ReportAppServer.ClientDoc;
using CrystalDecisions.ReportAppServer.Controllers;
using RD = CrystalDecisions.ReportAppServer.ReportDefModel;
using DD = CrystalDecisions.ReportAppServer.DataDefModel;

class Gen {
  static string tbl; // table name of the report being built

  static void Main(string[] a) {
    string src = a[0], outDir = a[1];
    Build(src, System.IO.Path.Combine(outDir, "Repres_ScheduleBalance_RepSummary.rpt"), RepSchema(), "RepName",
          "Representative wise - Schedule Balance Summary", "Representative");
    Build(src, System.IO.Path.Combine(outDir, "Count_ScheduleBalance_Summary.rpt"), CountSchema(), "CountName",
          "Count wise - Schedule Balance Summary", "Count");
  }

  // Result columns of T_Rpt_Reprs_ScheduleBalance_RepWiseSummary_Proc
  static DataTable RepSchema() {
    var t = new DataTable("RepWiseSummary");
    t.Columns.Add("RepresentativeId", typeof(int));
    t.Columns.Add("RepName", typeof(string));
    t.Columns.Add("TeamName", typeof(string));
    t.Columns.Add("TotalOrders", typeof(int));
    t.Columns.Add("TotalBookingItems", typeof(int));
    t.Columns.Add("TotalCustomers", typeof(int));
    AddQtyColumns(t);
    return t;
  }

  // Result columns of T_Rpt_Reprs_ScheduleBalance_CountSummary_Proc
  static DataTable CountSchema() {
    var t = new DataTable("CountSummary");
    t.Columns.Add("ProductId", typeof(int));
    t.Columns.Add("CountName", typeof(string));
    t.Columns.Add("TotalOrders", typeof(int));
    t.Columns.Add("TotalBookingItems", typeof(int));
    AddQtyColumns(t);
    return t;
  }

  static void AddQtyColumns(DataTable t) {
    foreach (var c in new[] { "OrderQty", "SchQty", "CancelQty", "ReturnQty", "SchBalance", "DeliveryBalance" })
      t.Columns.Add(c, typeof(int));
    t.Columns.Add("Unit", typeof(string));
  }

  static string Fld(string col) { return "{" + tbl + "." + col + "}"; }

  static DD.ISCRField FindField(ISCDReportClientDocument rcd, string col) {
    string ff = Fld(col);
    foreach (DD.ISCRTable t in rcd.Database.Tables)
      foreach (DD.ISCRField f in t.DataFields)
        if (string.Equals(f.FormulaForm, ff, StringComparison.OrdinalIgnoreCase)) return f;
    throw new Exception("Field not found: " + ff);
  }

  static RD.Section Sec(ISCDReportClientDocument rcd, string name) {
    foreach (RD.Area area in rcd.ReportDefinition.Areas)
      foreach (RD.Section s in area.Sections) if (s.Name == name) return s;
    throw new Exception("Section not found: " + name);
  }

  static RD.ISCRReportObject FindObj(RD.Section s, string name) {
    foreach (RD.ISCRReportObject o in s.ReportObjects) if (o.Name == name) return o;
    throw new Exception("Object not found: " + name + " in " + s.Name);
  }

  static void RemoveObjects(ReportObjectController ctl, RD.Section s, Predicate<RD.ISCRReportObject> which) {
    var list = new List<RD.ISCRReportObject>();
    foreach (RD.ISCRReportObject o in s.ReportObjects) if (which(o)) list.Add(o);
    foreach (var o in list) ctl.Remove(o);
  }

  static void SetText(RD.TextObject t, string text) { SetText(t, text, RD.CrAlignmentEnum.crAlignmentDefault); }
  static void SetText(RD.TextObject t, string text, RD.CrAlignmentEnum align) {
    var p = (RD.Paragraph)t.Paragraphs[0];
    if (align != RD.CrAlignmentEnum.crAlignmentDefault) p.Alignment = align;
    var first = (RD.ParagraphTextElement)p.ParagraphElements[0];
    first.Text = text;
    while (p.ParagraphElements.Count > 1) p.ParagraphElements.Remove(1);
    while (t.Paragraphs.Count > 1) t.Paragraphs.Remove(1);
  }

  static void Build(string src, string dst, DataTable schema, string groupCol, string title, string caption) {
    var rd = new ReportDocument();
    rd.Load(src);
    ISCDReportClientDocument rcd = rd.ReportClientDocument;
    var objCtl = rcd.ReportDefController.ReportObjectController;
    var secCtl = rcd.ReportDefController.ReportSectionController;

    RD.Section ph = Sec(rcd, "Section2"), gh = Sec(rcd, "GroupHeaderSection1"),
               det = Sec(rcd, "Section3"), rf = Sec(rcd, "Section4");

    // Templates (clones keep fonts / number formats)
    var nameTpl = (RD.FieldObject)FindObj(det, "GroupNameRepName1").Clone(true);
    var sumTpl  = (RD.FieldObject)FindObj(gh, "SumofSchBalance4").Clone(true);
    var textTpl = (RD.TextObject)FindObj(det, "Text8").Clone(true);
    var unitTpl = (RD.FieldObject)FindObj(ph, "Unit1").Clone(true);

    // Title
    var titleOld = (RD.TextObject)FindObj(ph, "Text18");
    var titleNew = (RD.TextObject)titleOld.Clone(true);
    SetText(titleNew, title);
    titleNew.Width = 6600;
    objCtl.Modify(titleOld, titleNew);

    // Drop everything bound to the old table: body objects, header filter fields (+ their labels), summaries
    foreach (var s in new[] { det, gh, Sec(rcd, "GroupFooterSection1"), rf })
      RemoveObjects(objCtl, s, o => true);
    var oldLabels = new HashSet<string> { "Text17", "Text1", "Text2", "Text12", "Text13" }; // Zone/Shade/Retailer/Cus/Product
    RemoveObjects(objCtl, Sec(rcd, "Section2"), o => o is RD.FieldObject || oldLabels.Contains(o.Name));
    var sums = new List<object>();
    foreach (object sf in rcd.DataDefinition.SummaryFields) sums.Add(sf);
    foreach (var sf in sums) rcd.DataDefController.SummaryFieldController.Remove(sf);

    // Swap the data source: add the procedure's column layout, regroup on it, remove the old table
    string oldAlias = ((DD.ISCRTable)rcd.Database.Tables[0]).Alias;
    var ds = new DataSet();
    ds.Tables.Add(schema);
    rcd.DatabaseController.AddDataSource(CrystalDecisions.ReportAppServer.DataSetConversion.DataSetConverter.Convert(ds));
    tbl = schema.TableName;

    var g = (DD.Group)rcd.DataDefinition.Groups[0];
    var ng = (DD.Group)g.Clone(true);
    ng.ConditionField = (DD.Field)FindField(rcd, groupCol);
    rcd.DataDefController.GroupController.Modify(g, ng);
    rcd.DatabaseController.RemoveTable(oldAlias);
    g = (DD.Group)rcd.DataDefinition.Groups[0];

    // Summaries: per group + grand total
    var bal = FindField(rcd, "SchBalance");
    var sGrp = new DD.SummaryField();
    sGrp.SummarizedField = (DD.Field)bal;
    sGrp.Operation = DD.CrSummaryOperationEnum.crSummaryOperationSum;
    sGrp.Group = g;
    rcd.DataDefController.SummaryFieldController.Add(-1, sGrp);
    var sAll = new DD.SummaryField();
    sAll.SummarizedField = (DD.Field)bal;
    sAll.Operation = DD.CrSummaryOperationEnum.crSummaryOperationSum;
    rcd.DataDefController.SummaryFieldController.Add(-1, sAll);

    // RAS drops a field object for each new summary into footers - remove them
    foreach (string secName in new[] { "GroupFooterSection1", "Section4" })
      RemoveObjects(objCtl, Sec(rcd, secName), o => true);
    ph = Sec(rcd, "Section2"); gh = Sec(rcd, "GroupHeaderSection1"); det = Sec(rcd, "Section3"); rf = Sec(rcd, "Section4");

    // Header: "Unit : <value>" on the title line, at the right side of the page
    var unitLblOld = (RD.TextObject)FindObj(ph, "Text16");
    var unitLbl = (RD.TextObject)unitLblOld.Clone(true);
    SetText(unitLbl, "Unit :", RD.CrAlignmentEnum.crAlignmentRight);
    Place(unitLbl, 8400, 1110, 900, 260);
    TextFont(unitLbl, true, 0x595959, 9, "Arial");
    objCtl.Modify(unitLblOld, unitLbl);
    var unit = (RD.FieldObject)unitTpl.Clone(true);
    unit.Name = "UnitValue"; unit.DataSourceName = Fld("Unit");
    unit.Format.HorizontalAlignment = RD.CrAlignmentEnum.crAlignmentLeft;
    Place(unit, 9360, 1110, 1560, 260);
    ApplyFont(unit.FontColor, false, 0x333333, 9, "Arial");
    objCtl.Add(unit, ph, -1);

    string grpSumForm = "Sum (" + Fld("SchBalance") + ", " + Fld(groupCol) + ")";
    string allSumForm = "Sum (" + Fld("SchBalance") + ")";

    // ------------------------------------------------------------------
    // Styling
    //   Table columns: [ SL (x0..xs) ][ Name (xs..x1) ][ Total Balance (x1..x2) ]
    //   Cells are box objects (shared edges on the same coordinates = single line);
    //   text is vertically centred inside each cell with a small inset.
    // ------------------------------------------------------------------
    const int x0 = 120, xs = 840, x1 = 8160, x2 = 10920, rowH = 340, txtH = 221, pad = 80, capTop = 1640;
    int txtTop = (rowH - txtH) / 2;
    const uint Brand = 0x9B6229;      // RGB(41, 98, 155)   - header row, title, rule (Crystal colours are BGR)
    const uint White = 0xFFFFFF;
    const uint Stripe = 0xFCF6F2;     // RGB(242, 246, 252) - every 2nd row
    const uint TotalFill = 0xF7EBDD;  // RGB(221, 235, 247) - grand total row
    const uint GridLine = 0xC8B9A8;   // RGB(168, 185, 200) - cell borders
    const uint Ink = 0x333333;        // body text
    const uint Muted = 0x7F7F7F;      // serial numbers

    // Title: larger, brand blue
    var t18 = (RD.TextObject)FindObj(ph, "Text18");
    var t18n = (RD.TextObject)t18.Clone(true);
    TextFont(t18n, true, Brand, 13, "Segoe UI");
    t18n.Top = 1040; t18n.Height = 380; t18n.Width = 7000;
    objCtl.Modify(t18, t18n);

    // Rule under the header: brand blue, thicker, same width as the table
    var l25 = (RD.LineObject)FindObj(ph, "Line25");
    var l25n = (RD.LineObject)l25.Clone(true);
    l25n.LineColor = Brand; l25n.LineThickness = 30; l25n.Left = x0; l25n.Right = x2;
    objCtl.Modify(l25, l25n);

    // Page header: column header row (brand blue, white bold text)
    secCtl.SetProperty(ph, CrReportSectionPropertyEnum.crReportSectionPropertyHeight, capTop + rowH);
    ph = Sec(rcd, "Section2");
    Row(objCtl, ph, "Cap", capTop, rowH, new[] { x0, xs, x1, x2 }, Brand, Brand);
    AddText(objCtl, ph, textTpl, "CapSl", "SL", RD.CrAlignmentEnum.crAlignmentHorizontalCenter, x0, xs, capTop + txtTop, txtH, pad, true, White);
    AddText(objCtl, ph, textTpl, "CapName", caption, RD.CrAlignmentEnum.crAlignmentLeft, xs, x1, capTop + txtTop, txtH, pad, true, White);
    AddText(objCtl, ph, textTpl, "CapBal", "Total Balance", RD.CrAlignmentEnum.crAlignmentRight, x1, x2, capTop + txtTop, txtH, pad, true, White);

    // Body rows: two group-header sections, odd rows plain and even rows striped
    secCtl.SetProperty(gh, CrReportSectionPropertyEnum.crReportSectionPropertyHeight, rowH);
    RD.Area ghArea = AreaOf(rcd, "GroupHeaderSection1");
    var ghEven = new RD.Section();
    ghEven.Kind = RD.CrAreaSectionKindEnum.crAreaSectionKindGroupHeader;
    ghEven.Name = "GroupHeaderSection1b";
    ghEven.Height = rowH;
    secCtl.Add(ghEven, ghArea, -1);
    gh = Sec(rcd, "GroupHeaderSection1");
    ghEven = OtherSection(rcd, ghArea, "GroupHeaderSection1");

    SetSuppressFormula(secCtl, gh, "GroupNumber mod 2 = 0");
    SetSuppressFormula(secCtl, ghEven, "GroupNumber mod 2 = 1");
    gh = Sec(rcd, "GroupHeaderSection1");
    ghEven = OtherSection(rcd, ghArea, "GroupHeaderSection1");

    foreach (var pair in new[] { new { S = gh, Fill = White, P = "Odd" }, new { S = ghEven, Fill = Stripe, P = "Even" } }) {
      Row(objCtl, pair.S, pair.P, 0, rowH, new[] { x0, xs, x1, x2 }, pair.Fill, GridLine);
      AddField(objCtl, pair.S, sumTpl, pair.P + "Sl", "GroupNumber", RD.CrAlignmentEnum.crAlignmentHorizontalCenter, x0, xs, txtTop, txtH, pad, false, Muted);
      AddField(objCtl, pair.S, nameTpl, pair.P + "Name", "GroupName (" + Fld(groupCol) + ")", RD.CrAlignmentEnum.crAlignmentLeft, xs, x1, txtTop, txtH, pad, false, Ink);
      AddField(objCtl, pair.S, sumTpl, pair.P + "Bal", grpSumForm, RD.CrAlignmentEnum.crAlignmentRight, x1, x2, txtTop, txtH, pad, false, Ink);
    }

    // Detail hidden
    det = Sec(rcd, "Section3");
    var detFmt = (RD.SectionFormat)det.Format.Clone(true);
    detFmt.EnableSuppress = true;
    secCtl.SetProperty(det, CrReportSectionPropertyEnum.crReportSectionPropertyFormat, detFmt);

    // Report footer: grand total row (light blue, bold brand blue), directly under the last row
    rf = Sec(rcd, "Section4");
    secCtl.SetProperty(rf, CrReportSectionPropertyEnum.crReportSectionPropertyHeight, rowH + 120);
    rf = Sec(rcd, "Section4");
    Row(objCtl, rf, "Tot", 0, rowH, new[] { x0, x1, x2 }, TotalFill, GridLine);
    AddText(objCtl, rf, textTpl, "GrandLbl", "Grand Total", RD.CrAlignmentEnum.crAlignmentRight, x0, x1, txtTop, txtH, pad, true, Brand);
    AddField(objCtl, rf, sumTpl, "GrandBalance", allSumForm, RD.CrAlignmentEnum.crAlignmentRight, x1, x2, txtTop, txtH, pad, true, Brand);

    if (System.IO.File.Exists(dst)) System.IO.File.Delete(dst);
    rd.SaveAs(dst);
    rd.Close();
    Console.WriteLine("Saved " + dst);
  }

  // ---------------------------------------------------------------------
  // Layout helpers
  // ---------------------------------------------------------------------
  static void Place(RD.ISCRReportObject o, int left, int top, int width, int height) {
    o.Left = left; o.Top = top; o.Width = width; o.Height = height;
  }

  // One table row: a box per cell between consecutive x edges
  static void Row(ReportObjectController ctl, RD.Section s, string prefix, int top, int h, int[] edges, uint fill, uint line) {
    for (int i = 0; i + 1 < edges.Length; i++) {
      var b = new RD.BoxObject();
      b.Name = prefix + "Box" + i; b.SectionName = s.Name; b.EndSectionName = s.Name;
      b.Left = edges[i]; b.Right = edges[i + 1]; b.Top = top; b.Bottom = top + h;
      b.LineStyle = RD.CrLineStyleEnum.crLineStyleSingle;
      b.LineThickness = 10;
      b.LineColor = line;
      b.FillColor = fill;
      ctl.Add(b, s, -1);
    }
  }

  static void AddText(ReportObjectController ctl, RD.Section s, RD.TextObject tpl, string name, string text,
                      RD.CrAlignmentEnum align, int left, int right, int top, int h, int pad, bool bold, uint color) {
    var t = (RD.TextObject)tpl.Clone(true);
    SetText(t, text, align);
    t.Name = name;
    Place(t, left + pad, top, right - left - 2 * pad, h);
    TextFont(t, bold, color, 9, "Arial");
    NoBorder(t);
    ctl.Add(t, s, -1);
  }

  static void AddField(ReportObjectController ctl, RD.Section s, RD.FieldObject tpl, string name, string source,
                       RD.CrAlignmentEnum align, int left, int right, int top, int h, int pad, bool bold, uint color) {
    var f = (RD.FieldObject)tpl.Clone(true);
    f.Name = name;
    f.DataSourceName = source;
    f.Format.HorizontalAlignment = align;
    Place(f, left + pad, top, right - left - 2 * pad, h);
    ApplyFont(f.FontColor, bold, color, 9, "Arial");
    NoBorder(f);
    ctl.Add(f, s, -1);
  }

  static RD.Area AreaOf(ISCDReportClientDocument rcd, string sectionName) {
    foreach (RD.Area area in rcd.ReportDefinition.Areas)
      foreach (RD.Section s in area.Sections) if (s.Name == sectionName) return area;
    throw new Exception("Area not found for " + sectionName);
  }

  // The section of the given area that is not 'exceptName' (the newly added one)
  static RD.Section OtherSection(ISCDReportClientDocument rcd, RD.Area area, string exceptName) {
    foreach (RD.Area a in rcd.ReportDefinition.Areas) {
      if (a.Name != area.Name) continue;
      foreach (RD.Section s in a.Sections) if (s.Name != exceptName) return s;
    }
    throw new Exception("Second section not found in area " + area.Name);
  }

  static void SetSuppressFormula(ReportSectionController secCtl, RD.Section s, string formula) {
    var fmt = (RD.SectionFormat)s.Format.Clone(true);
    var cf = new RD.ConditionFormula();
    cf.Text = formula;
    fmt.ConditionFormulas[RD.CrSectionAreaFormatConditionFormulaTypeEnum.crSectionAreaConditionFormulaTypeEnableSuppress] = cf;
    secCtl.SetProperty(s, CrReportSectionPropertyEnum.crReportSectionPropertyFormat, fmt);
  }

  static void NoBorder(RD.ISCRReportObject o) {
    RD.Border b = o.Border;
    var none = RD.CrLineStyleEnum.crLineStyleNoLine;
    b.LeftLineStyle = none; b.RightLineStyle = none; b.TopLineStyle = none; b.BottomLineStyle = none;
  }

  static void ApplyFont(RD.FontColor fc, bool bold, uint color, int size, string face) {
    fc.Font.Name = face;
    fc.Font.Size = size;
    fc.Font.Bold = bold;
    fc.Color = color;
  }

  static void TextFont(RD.TextObject t, bool bold, uint color, int size, string face) {
    foreach (RD.Paragraph p in t.Paragraphs)
      foreach (object e in p.ParagraphElements) {
        var te = e as RD.ParagraphTextElement;
        if (te != null) ApplyFont(te.FontColor, bold, color, size, face);
      }
  }
}
