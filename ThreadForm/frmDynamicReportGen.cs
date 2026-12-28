using CrystalDecisions.CrystalReports.Engine;
using CrystalDecisions.Shared;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace KDS_Thread.ThreadForm
{
    /// <summary>
    /// Server-driven report generator.
    ///  - ReportMaster      : which reports exist, their .rpt path and the SP / SQL that feeds them.
    ///  - ReportParameters  : which inputs each report needs and how to render them (UIType).
    /// Adding a new report = insert rows in those two tables + drop the .rpt in \Report. No code change.
    ///
    /// Supported UIType values (case-insensitive):
    ///   Date      -> DateTimePicker   (DefaultValue: day offset from server date, e.g. "0", "-7", or "MonthStart")
    ///   Combo     -> ComboBox         (LookupQuery: SELECT Id, Name ...  first column = value, second = text)
    ///   Unit      -> ComboBox         (built-in lookup on location_info with 'All' = 0)
    ///   Rep       -> ComboBox         (built-in: reps with SalesCube category-3 bookings, 'All' = 0)
    ///   Text      -> TextBox
    ///   Number    -> NumericUpDown
    ///   Check     -> CheckBox         (passes 1 / 0)
    ///   Hidden    -> no control       (always passes DefaultValue: "0" -> int 0, "" -> empty string)
    /// </summary>
    public partial class frmDynamicReportGen : Form
    {
        private readonly clsCommonFunctions dbConCrUser = new clsCommonFunctions();

        private const string UnitLookupSql =
            "SELECT 0 AS Id, 'All' AS Loc_Name UNION ALL SELECT Id, Loc_Name FROM dbo.location_info";

        private DateTime serverDate = DateTime.Today;
        private bool loadingReports;
        private int paramRowCount;
        private bool syncingCountWise;

        // Designer layout, captured on Load, so the form can grow for many parameters and shrink back
        private int baseHostHeight, baseCardHeight, basePreviewTop, baseRefreshTop, baseFormHeight;

        // Parameter definitions + the control created for each one, for the selected report
        private readonly List<ReportParamDef> currentParams = new List<ReportParamDef>();

        private class ReportParamDef
        {
            public string ParameterName;   // e.g. @FromDate
            public string UIType;
            public string DisplayLabel;
            public string LookupQuery;
            public string DefaultValue;
            public Control InputControl;
        }

        public frmDynamicReportGen()
        {
            InitializeComponent();
        }

        private void frmDynamicReportGen_Load(object sender, EventArgs e)
        {
            // Parameters must always be visible: no scrolling, the grid is fitted by FitParameterLayout()
            pnlHost.AutoScroll = false;
            baseHostHeight = pnlHost.Height;
            baseCardHeight = pnlCard.Height;
            basePreviewTop = btnPreview.Top;
            baseRefreshTop = btnRefresh.Top;
            baseFormHeight = Height;

            try
            {
                try { serverDate = dbConCrUser.GetServerCurrentDateTime().Date; }
                catch { serverDate = DateTime.Today; }
                if (serverDate == DateTime.MinValue) serverDate = DateTime.Today;

                loadingReports = true;
                DataTable dtReports = dbConCrUser.ExecuteDataTable(
                    "SELECT ReportId, ReportName FROM dbo.ReportMaster WHERE IsActive = 1 ORDER BY ReportName",
                    CommandType.Text);

                DataRow blank = dtReports.NewRow();
                blank["ReportId"] = 0;
                blank["ReportName"] = "-- Select Report --";
                dtReports.Rows.InsertAt(blank, 0);

                cmbReportList.DataSource = dtReports;
                cmbReportList.ValueMember = "ReportId";
                cmbReportList.DisplayMember = "ReportName";
                cmbReportList.SelectedIndex = 0;

                loadingReports = false;
                chkCountWise.Visible = FindReportIndex(RepSummaryKey) >= 0 && FindReportIndex(CountSummaryKey) >= 0;

                // Representative Summary is the default report
                int defaultIndex = FindReportIndex(RepSummaryKey);
                if (defaultIndex >= 0) cmbReportList.SelectedIndex = defaultIndex;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading report list: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                loadingReports = false;
            }
        }

        private int SelectedReportId
        {
            get
            {
                if (cmbReportList.SelectedValue == null) return 0;
                int id;
                return int.TryParse(cmbReportList.SelectedValue.ToString(), out id) ? id : 0;
            }
        }

        private void cmbReportList_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (loadingReports) return;

            // keep the checkbox in step with a report picked from the list
            syncingCountWise = true;
            int countIndex = FindReportIndex(CountSummaryKey);
            chkCountWise.Checked = countIndex >= 0 && cmbReportList.SelectedIndex == countIndex;
            syncingCountWise = false;

            BuildParameterControls(SelectedReportId);
        }

        // Matched against ReportMaster.ReportName
        private const string RepSummaryKey = "Representative Summary";
        private const string CountSummaryKey = "Count Summary";

        private int FindReportIndex(string nameKey)
        {
            var dt = cmbReportList.DataSource as DataTable;
            if (dt == null) return -1;
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                if (Convert.ToString(dt.Rows[i]["ReportName"]).IndexOf(nameKey, StringComparison.OrdinalIgnoreCase) >= 0)
                    return i;
            }
            return -1;
        }

        // Checked -> Count Summary, unchecked -> Representative Summary. Unit / Sales Rep. choices are kept.
        private void chkCountWise_CheckedChanged(object sender, EventArgs e)
        {
            if (syncingCountWise) return;
            int index = FindReportIndex(chkCountWise.Checked ? CountSummaryKey : RepSummaryKey);
            if (index < 0 || index == cmbReportList.SelectedIndex) return;

            var chosen = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (ReportParamDef def in currentParams)
            {
                var cmb = def.InputControl as SearchableComboBox;
                if (cmb != null) chosen[def.ParameterName] = Convert.ToString(cmb.Value);
            }

            cmbReportList.SelectedIndex = index;

            // Unit before Sales Rep.: changing the unit reloads the representative list
            foreach (bool reps in new[] { false, true })
            {
                foreach (ReportParamDef def in currentParams)
                {
                    var cmb = def.InputControl as SearchableComboBox;
                    string value;
                    if (cmb != null && IsRepType(def) == reps && chosen.TryGetValue(def.ParameterName, out value))
                        cmb.TrySelect(value);
                }
            }
        }

        // ------------------------------------------------------------------
        // Dynamic parameter UI
        // ------------------------------------------------------------------
        private void BuildParameterControls(int reportId)
        {
            pnlParams.SuspendLayout();
            try
            {
                var old = new Control[pnlParams.Controls.Count];
                pnlParams.Controls.CopyTo(old, 0);
                pnlParams.Controls.Clear();
                foreach (Control c in old) c.Dispose();
                pnlParams.RowStyles.Clear();
                pnlParams.RowCount = 1; // TableLayoutPanel does not allow 0
                paramRowCount = 0;
                currentParams.Clear();

                if (reportId <= 0) return;

                DataTable dtParams = dbConCrUser.ExecuteDataTable(
                    "SELECT * FROM dbo.ReportParameters WHERE ReportId = @ReportId AND IsActive = 1",
                    CommandType.Text,
                    new[] { new SqlParameter("@ReportId", reportId) });

                // Optional columns – the form works with or without them
                bool hasLabel = dtParams.Columns.Contains("DisplayLabel");
                bool hasLookup = dtParams.Columns.Contains("LookupQuery");
                bool hasDefault = dtParams.Columns.Contains("DefaultValue");
                bool hasSort = dtParams.Columns.Contains("SortOrder");

                DataView view = dtParams.DefaultView;
                view.Sort = hasSort ? "SortOrder ASC, ParamId ASC" : "ParamId ASC";

                foreach (DataRowView r in view)
                {
                    var def = new ReportParamDef
                    {
                        ParameterName = NormalizeParamName(Convert.ToString(r["ParameterName"])),
                        UIType = Convert.ToString(r["UIType"]).Trim(),
                        DisplayLabel = hasLabel ? Convert.ToString(r["DisplayLabel"]) : "",
                        LookupQuery = hasLookup ? Convert.ToString(r["LookupQuery"]) : "",
                        DefaultValue = hasDefault ? Convert.ToString(r["DefaultValue"]) : ""
                    };
                    if (string.IsNullOrWhiteSpace(def.DisplayLabel))
                        def.DisplayLabel = def.ParameterName.TrimStart('@');

                    if (IsHiddenType(def))
                    {
                        // No control on screen – value always comes from DefaultValue
                        def.InputControl = null;
                    }
                    else
                    {
                        def.InputControl = CreateInputControl(def);
                        AddParamRow(def);
                    }
                    currentParams.Add(def);
                }

                WireRepresentativeDropdowns();

                if (!currentParams.Exists(p => p.InputControl != null))
                {
                    var lbl = new Label
                    {
                        Text = "This report has no parameters.",
                        AutoSize = true,
                        Font = ParamFont,
                        ForeColor = Color.DimGray,
                        Margin = new Padding(3, 8, 3, 3)
                    };
                    pnlParams.RowCount = 1;
                    if (pnlParams.RowStyles.Count == 0)
                        pnlParams.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                    pnlParams.Controls.Add(lbl, 0, 0);
                    pnlParams.SetColumnSpan(lbl, 4);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading report parameters: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                pnlParams.ResumeLayout(true);
                FitParameterLayout();
            }
        }

        // Same look as frmRpt_RepScheduleBalance
        private static readonly Font ParamFont = new Font("Segoe UI", 9F, FontStyle.Bold);

        // Two label/control pairs per row: [label][control]   [label][control]
        private void AddParamRow(ReportParamDef def)
        {
            int index = paramRowCount++;
            int row = index / 2;
            int col = (index % 2) * 2;

            if (row + 1 > pnlParams.RowStyles.Count)
                pnlParams.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            pnlParams.RowCount = Math.Max(1, row + 1);

            var lbl = new Label
            {
                Text = def.DisplayLabel.Trim() + " :",
                AutoSize = true,
                Font = ParamFont,
                ForeColor = SystemColors.ControlText,
                Anchor = AnchorStyles.Right,
                Margin = new Padding(2, 8, 4, 8)
            };

            Control c = def.InputControl;
            c.Font = ParamFont;
            c.Anchor = AnchorStyles.Left;
            c.Margin = new Padding(2, 5, 2, 5);
            if (!(c is CheckBox))
            {
                c.BackColor = Color.GhostWhite; // width is set by FitParameterLayout()
            }
            var cmb = c as ComboBox;
            if (cmb != null) cmb.FlatStyle = FlatStyle.Popup;

            pnlParams.Controls.Add(lbl, col, row);
            pnlParams.Controls.Add(c, col + 1, row);
        }

        /// <summary>
        /// Keeps every parameter visible regardless of designer column widths or screen scaling:
        ///  - the 4 grid columns are sized to fill exactly the width of pnlHost (no horizontal scroll)
        ///  - pnlHost, the card, the buttons and the form are resized to exactly fit the rows (grow or shrink)
        /// </summary>
        private void FitParameterLayout()
        {
            if (pnlParams.ColumnStyles.Count < 4) return;

            // Label columns: as wide as the widest label
            int labelW = 60;
            foreach (Control ctl in pnlParams.Controls)
            {
                var lbl = ctl as Label;
                if (lbl == null || pnlParams.GetColumnSpan(lbl) > 1) continue;
                labelW = Math.Max(labelW, lbl.PreferredWidth + lbl.Margin.Horizontal);
            }

            // Input columns: share the remaining width
            int avail = pnlHost.ClientSize.Width;
            int inputW = Math.Max(80, (avail - 2 * labelW) / 2);

            pnlParams.SuspendLayout();
            pnlParams.ColumnStyles[0] = new ColumnStyle(SizeType.Absolute, labelW);
            pnlParams.ColumnStyles[1] = new ColumnStyle(SizeType.Absolute, inputW);
            pnlParams.ColumnStyles[2] = new ColumnStyle(SizeType.Absolute, labelW);
            pnlParams.ColumnStyles[3] = new ColumnStyle(SizeType.Absolute, inputW);
            foreach (ReportParamDef def in currentParams)
            {
                Control c = def.InputControl;
                if (c == null || c is CheckBox) continue;
                c.Width = inputW - c.Margin.Horizontal - 2;
            }
            pnlParams.ResumeLayout(true);

            // Height: the card hugs its rows (at least one row high) - grows for many parameters, shrinks for few
            int needed = pnlParams.GetPreferredSize(new Size(avail, 0)).Height;
            int minHost = cmbReportList.Height + 16;
            int extra = Math.Max(minHost, needed) + 8 - baseHostHeight;
            pnlHost.Height = baseHostHeight + extra;
            pnlCard.Height = baseCardHeight + extra;
            btnPreview.Top = basePreviewTop + extra;
            btnRefresh.Top = baseRefreshTop + extra;
            Height = baseFormHeight + extra;
        }

        private Control CreateInputControl(ReportParamDef def)
        {
            switch (def.UIType.ToLowerInvariant())
            {
                case "date":
                case "datetime":
                    {
                        var dtp = new DateTimePicker
                        {
                            Format = DateTimePickerFormat.Custom,
                            CustomFormat = "dd-MMM-yyyy",
                            Width = 200,
                            Value = ResolveDefaultDate(def.DefaultValue)
                        };
                        return dtp;
                    }

                case "unit":
                case "combo":
                case "dropdown":
                    {
                        var cmb = new SearchableComboBox { Width = 320 };
                        string sql = def.UIType.Equals("unit", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(def.LookupQuery)
                            ? UnitLookupSql
                            : def.LookupQuery;

                        if (!string.IsNullOrWhiteSpace(sql))
                        {
                            cmb.Bind(dbConCrUser.ExecuteDataTable(sql, CommandType.Text));
                            cmb.TrySelect(def.DefaultValue);
                        }
                        return cmb;
                    }

                case "rep":
                case "representative":
                    // Filled (and re-filled on Unit change) by WireRepresentativeDropdowns
                    return new SearchableComboBox { Width = 320 };

                case "number":
                case "int":
                case "decimal":
                    {
                        var num = new NumericUpDown
                        {
                            Width = 120,
                            Minimum = decimal.MinValue,
                            Maximum = decimal.MaxValue,
                            DecimalPlaces = def.UIType.Equals("decimal", StringComparison.OrdinalIgnoreCase) ? 2 : 0
                        };
                        decimal d;
                        if (decimal.TryParse(def.DefaultValue, out d)) num.Value = d;
                        return num;
                    }

                case "check":
                case "checkbox":
                case "bool":
                    {
                        var chk = new CheckBox { AutoSize = true, Text = "" };
                        string dv = (def.DefaultValue ?? "").Trim();
                        chk.Checked = dv == "1" || dv.Equals("true", StringComparison.OrdinalIgnoreCase);
                        return chk;
                    }

                default: // "text" and anything unknown
                    return new TextBox { Width = 320, Text = def.DefaultValue ?? "" };
            }
        }

        private static bool IsHiddenType(ReportParamDef d)
        {
            return d.UIType.Equals("hidden", StringComparison.OrdinalIgnoreCase);
        }

        // Hidden value: whole number -> int, anything else (including '') -> string
        private static object GetHiddenValue(string defaultValue)
        {
            string dv = defaultValue ?? "";
            int i;
            if (int.TryParse(dv.Trim(), out i)) return i;
            return dv;
        }

        private static bool IsRepType(ReportParamDef d)
        {
            return d.UIType.Equals("rep", StringComparison.OrdinalIgnoreCase)
                || d.UIType.Equals("representative", StringComparison.OrdinalIgnoreCase);
        }

        // Representatives come from the same source the schedule-balance procedures report on
        // (SalesCube bookings, CategoryId = 3), so every rep in the report is selectable and the ids match.
        // A booking's unit is only known from its schedule, so the list is not filtered by Unit.
        private const string RepLookupSql = @"
            SELECT DISTINCT r.RepresentativeId AS id, r.RepresentativeName AS name_value
            FROM SalesCube.dbo.BookingMain AS bm WITH (NOLOCK)
            INNER JOIN SalesCube.dbo.Representative AS r ON bm.RepresentativeId = r.RepresentativeId
            WHERE bm.CategoryId = 3
              AND bm.BookingDate > '2024-12-01'
            ORDER BY r.RepresentativeName";

        private void WireRepresentativeDropdowns()
        {
            foreach (ReportParamDef rd in currentParams.FindAll(IsRepType))
                LoadRepresentativeCombo((SearchableComboBox)rd.InputControl, rd.DefaultValue);
        }

        private void LoadRepresentativeCombo(SearchableComboBox cmb, string defaultValue)
        {
            object previous = cmb.Value;

            DataTable dt = dbConCrUser.ExecuteDataTable(RepLookupSql, CommandType.Text);

            var list = new DataTable();
            list.Columns.Add("Id", typeof(int));
            list.Columns.Add("Name", typeof(string));
            list.Rows.Add(0, "All");
            string idCol = dt.Columns.Contains("id") ? "id" : (dt.Columns.Count > 0 ? dt.Columns[0].ColumnName : null);
            string nameCol = dt.Columns.Contains("name_value") ? "name_value" : (dt.Columns.Count > 1 ? dt.Columns[1].ColumnName : idCol);
            if (idCol != null)
            {
                foreach (DataRow r in dt.Rows)
                {
                    int id;
                    if (int.TryParse(Convert.ToString(r[idCol]), out id) && id != 0)
                        list.Rows.Add(id, Convert.ToString(r[nameCol]));
                }
            }

            cmb.Bind(list); // selects "All"

            // keep previous choice if still in the list, else default, else "All"
            string keep = previous != null ? previous.ToString() : defaultValue;
            cmb.TrySelect(keep);
        }

        private DateTime ResolveDefaultDate(string defaultValue)
        {
            string dv = (defaultValue ?? "").Trim();
            if (dv.Equals("MonthStart", StringComparison.OrdinalIgnoreCase))
                return new DateTime(serverDate.Year, serverDate.Month, 1);
            if (dv.Equals("MonthEnd", StringComparison.OrdinalIgnoreCase))
                return new DateTime(serverDate.Year, serverDate.Month, 1).AddMonths(1).AddDays(-1);

            int offset;
            if (int.TryParse(dv, out offset)) return serverDate.AddDays(offset);
            return serverDate;
        }

        private static string NormalizeParamName(string name)
        {
            name = (name ?? "").Trim();
            return name.StartsWith("@") ? name : "@" + name;
        }

        private object GetParamValue(ReportParamDef def)
        {
            Control c = def.InputControl;
            if (c == null) return GetHiddenValue(def.DefaultValue);

            var dtp = c as DateTimePicker;
            if (dtp != null) return dtp.Value.Date;

            var cmb = c as SearchableComboBox;
            if (cmb != null)
            {
                cmb.ResolveText(); // Enter key reaches Preview without leaving the box
                return cmb.Value ?? DBNull.Value;
            }

            var num = c as NumericUpDown;
            if (num != null)
                return num.DecimalPlaces == 0 ? (object)Convert.ToInt32(num.Value) : num.Value;

            var chk = c as CheckBox;
            if (chk != null) return chk.Checked ? 1 : 0;

            string txt = c.Text.Trim();
            return txt.Length == 0 ? (object)DBNull.Value : txt;
        }

        // ------------------------------------------------------------------
        // Preview
        // ------------------------------------------------------------------
        private void btnPreview_Click(object sender, EventArgs e)
        {
            int reportId = SelectedReportId;
            if (reportId <= 0)
            {
                MessageBox.Show("Please select a report first.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbReportList.Focus();
                return;
            }

            // Basic validation: From Date must not be after To Date
            ReportParamDef fromDef = currentParams.Find(p => p.ParameterName.Equals("@FromDate", StringComparison.OrdinalIgnoreCase));
            ReportParamDef toDef = currentParams.Find(p => p.ParameterName.Equals("@ToDate", StringComparison.OrdinalIgnoreCase));
            if (fromDef != null && toDef != null &&
                fromDef.InputControl is DateTimePicker && toDef.InputControl is DateTimePicker &&
                ((DateTimePicker)fromDef.InputControl).Value.Date > ((DateTimePicker)toDef.InputControl).Value.Date)
            {
                MessageBox.Show("From Date cannot be greater than To Date.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            GenerateDynamicReport(reportId);
        }

        private void GenerateDynamicReport(int reportId)
        {
            frmLoader load = new frmLoader();
            ReportDocument cryReport = null;
            bool shown = false;

            try
            {
                Cursor = Cursors.WaitCursor;
                btnPreview.Enabled = false;
                load.Show();
                load.TopMost = true;
                Application.DoEvents();

                // 1. Report metadata
                DataTable dtMeta = dbConCrUser.ExecuteDataTable(
                    "SELECT ReportName, ReportPath, QueryType, QueryString FROM dbo.ReportMaster WHERE ReportId = @ReportId AND IsActive = 1",
                    CommandType.Text,
                    new[] { new SqlParameter("@ReportId", reportId) });

                if (dtMeta.Rows.Count == 0)
                {
                    load.Close();
                    MessageBox.Show("Report configuration not found or inactive.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                DataRow meta = dtMeta.Rows[0];
                string reportName = Convert.ToString(meta["ReportName"]);
                string reportPath = Convert.ToString(meta["ReportPath"]).Trim();
                string queryType = Convert.ToString(meta["QueryType"]).Trim();
                string queryString = Convert.ToString(meta["QueryString"]).Trim();

                // "\Report\x.rpt" -> relative to the exe; "C:\..." or "\\server\..." -> used as-is
                bool absolute = reportPath.StartsWith(@"\\") || (reportPath.Length > 1 && reportPath[1] == ':');
                string fullPath = absolute
                    ? reportPath
                    : Path.Combine(Application.StartupPath, reportPath.TrimStart('\\', '/'));

                if (!File.Exists(fullPath))
                {
                    load.Close();
                    MessageBox.Show("Report file not found:\n" + fullPath, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                if (string.IsNullOrWhiteSpace(queryString))
                {
                    load.Close();
                    MessageBox.Show("No query / stored procedure configured for this report.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // 2. Collect values from the dynamic controls
                var values = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                var sqlParams = new List<SqlParameter>();
                foreach (ReportParamDef def in currentParams)
                {
                    object val = GetParamValue(def);
                    values[def.ParameterName] = val;
                    sqlParams.Add(new SqlParameter(def.ParameterName, val ?? DBNull.Value));
                }

                // 3. Fetch data on the server
                CommandType cmdType = queryType.Equals("StoredProcedure", StringComparison.OrdinalIgnoreCase)
                    ? CommandType.StoredProcedure
                    : CommandType.Text;

                // SP parameters not configured in ReportParameters get a safe default
                if (cmdType == CommandType.StoredProcedure)
                    AddMissingProcedureParameters(queryString, values, sqlParams);
                DataTable dtReportData = dbConCrUser.ExecuteDataTable(queryString, cmdType, sqlParams);

                if (dtReportData.Rows.Count == 0)
                {
                    load.Close();
                    MessageBox.Show("There is no data available to show for this report.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // 4. Load .rpt and bind
                cryReport = new ReportDocument();
                cryReport.Load(fullPath);
                cryReport.SetDataSource(dtReportData);
                dbConCrUser.SetReportLogon(cryReport);

                // 5. Pass values to Crystal parameter fields that exist in the .rpt
                //    (matches both "@FromDate" and "FromDate" naming in the report)
                foreach (ParameterFieldDefinition pf in cryReport.DataDefinition.ParameterFields)
                {
                    if (!string.IsNullOrEmpty(pf.ReportName)) continue; // sub-report parameter
                    object val;
                    if (values.TryGetValue(NormalizeParamName(pf.Name), out val))
                        cryReport.SetParameterValue(pf.Name, val == DBNull.Value ? null : val);
                }

                // 6. Show the viewer
                frmReportLoader rptForm = new frmReportLoader();
                ReportDocument docToDispose = cryReport;
                rptForm.FormClosed += delegate
                {
                    try { docToDispose.Close(); docToDispose.Dispose(); } catch { }
                };
                rptForm.crViewer.ReportSource = cryReport;
                rptForm.Text = reportName;
                rptForm.crViewer.DisplayGroupTree = false;
                rptForm.UseWaitCursor = false;
                rptForm.crViewer.Refresh();
                load.Close();
                rptForm.Show();
                shown = true;
            }
            catch (Exception ex)
            {
                if (!load.IsDisposed) load.Close();
                MessageBox.Show(ex.Message, "ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!shown && cryReport != null)
                {
                    try { cryReport.Close(); cryReport.Dispose(); } catch { }
                }
                if (!load.IsDisposed) load.Close();
                btnPreview.Enabled = true;
                Cursor = Cursors.Default;
            }
        }

        /// <summary>
        /// Reads the stored procedure's input parameters from SQL Server and adds any that the
        /// screen did not supply: numbers/bit -> 0, text -> '', dates -> server date, others -> NULL.
        /// </summary>
        private void AddMissingProcedureParameters(string procName, Dictionary<string, object> values, List<SqlParameter> sqlParams)
        {
            DataTable dtSpParams = dbConCrUser.ExecuteDataTable(
                @"SELECT p.name AS ParamName, TYPE_NAME(p.user_type_id) AS TypeName
                  FROM sys.parameters p
                  WHERE p.object_id = OBJECT_ID(@ProcName) AND p.is_output = 0 AND p.name <> ''
                  ORDER BY p.parameter_id",
                CommandType.Text,
                new[] { new SqlParameter("@ProcName", procName) });

            foreach (DataRow r in dtSpParams.Rows)
            {
                string name = NormalizeParamName(Convert.ToString(r["ParamName"]));
                if (values.ContainsKey(name)) continue;

                object val;
                switch (Convert.ToString(r["TypeName"]).ToLowerInvariant())
                {
                    case "int": case "bigint": case "smallint": case "tinyint": case "bit":
                        val = 0; break;
                    case "decimal": case "numeric": case "money": case "smallmoney": case "float": case "real":
                        val = 0m; break;
                    case "char": case "varchar": case "nchar": case "nvarchar": case "text": case "ntext":
                        val = ""; break;
                    case "date": case "datetime": case "datetime2": case "smalldatetime": case "datetimeoffset":
                        val = serverDate; break;
                    default:
                        val = DBNull.Value; break;
                }

                values[name] = val;
                sqlParams.Add(new SqlParameter(name, val));
            }
        }

        // Reset all parameter inputs of the selected report to their defaults
        private void btnRefresh_Click(object sender, EventArgs e)
        {
            BuildParameterControls(SelectedReportId);
        }
    }
}
