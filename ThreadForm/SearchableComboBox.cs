using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Windows.Forms;

namespace KDS_Thread.ThreadForm
{
    /// <summary>
    /// ComboBox with type-to-search: the list is narrowed to entries containing the typed text.
    /// The chosen entry is read from Value; typed text that matches nothing falls back to the last choice.
    /// </summary>
    [DesignerCategory("Code")]
    public class SearchableComboBox : ComboBox
    {
        private class Item
        {
            public object Id;
            public string Name;
            public override string ToString() { return Name; }
        }

        private readonly List<Item> all = new List<Item>();
        private Item current;

        public event EventHandler ValueChanged;

        public SearchableComboBox()
        {
            DropDownStyle = ComboBoxStyle.DropDown;
            MaxDropDownItems = 12;
        }

        /// <summary>Id of the chosen entry, or null when the list is empty.</summary>
        public object Value
        {
            get { return current == null ? null : current.Id; }
        }

        /// <summary>First column = value, second column (if any) = text. Selects the first row.</summary>
        public void Bind(DataTable table)
        {
            all.Clear();
            if (table.Columns.Count > 0)
            {
                int nameCol = table.Columns.Count > 1 ? 1 : 0;
                foreach (DataRow r in table.Rows)
                    all.Add(new Item { Id = r[0], Name = Convert.ToString(r[nameCol]) });
            }
            ShowItems(all);
            Commit(all.Count > 0 ? all[0] : null);
        }

        /// <summary>Selects the entry with this id. Returns false when there is no such entry.</summary>
        public bool TrySelect(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            Item match = all.Find(i => Convert.ToString(i.Id).Equals(id.Trim(), StringComparison.OrdinalIgnoreCase));
            if (match == null) return false;
            Commit(match);
            return true;
        }

        /// <summary>Turns whatever is in the edit box into a real selection.</summary>
        public void ResolveText()
        {
            string text = Text.Trim();
            Item match = null;
            bool unchanged = current != null && text.Equals(current.Name.Trim(), StringComparison.CurrentCultureIgnoreCase);
            if (!unchanged && text.Length > 0)
            {
                List<Item> found = Search(text);
                if (found.Count > 0) match = found[0];
            }
            Commit(match ?? current);
        }

        // Exact match first, then "starts with", then "contains"
        private List<Item> Search(string text)
        {
            var exact = new List<Item>();
            var starts = new List<Item>();
            var contains = new List<Item>();
            foreach (Item i in all)
            {
                int at = i.Name.IndexOf(text, StringComparison.CurrentCultureIgnoreCase);
                if (at < 0) continue;
                if (i.Name.Trim().Equals(text, StringComparison.CurrentCultureIgnoreCase)) exact.Add(i);
                else if (at == 0) starts.Add(i);
                else contains.Add(i);
            }
            exact.AddRange(starts);
            exact.AddRange(contains);
            return exact;
        }

        private void ShowItems(List<Item> items)
        {
            BeginUpdate();
            Items.Clear();
            Items.AddRange(items.ToArray());
            EndUpdate();
        }

        // Restores the full list, shows the item and raises ValueChanged if the choice is new
        private void Commit(Item item)
        {
            if (Items.Count != all.Count || (all.Count > 0 && Items[0] != all[0])) ShowItems(all);

            SelectedItem = item;
            Text = item == null ? "" : item.Name;

            if (item == current) return;
            current = item;
            if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
        }

        protected override void OnTextUpdate(EventArgs e)
        {
            base.OnTextUpdate(e);

            string typed = Text;
            int caret = SelectionStart;
            ShowItems(typed.Trim().Length == 0 ? all : Search(typed.Trim()));

            if (!DroppedDown)
            {
                DroppedDown = true;
                Cursor.Current = Cursors.Default; // opening the list hides the mouse pointer otherwise
            }

            // Rebuilding / opening the list overwrites the edit box: put the typed text back
            SelectedIndex = -1;
            Text = typed;
            SelectionStart = caret;
        }

        protected override void OnSelectionChangeCommitted(EventArgs e)
        {
            base.OnSelectionChangeCommitted(e);
            var item = SelectedItem as Item;
            if (item != null) BeginInvoke((Action)(() => Commit(item)));
        }

        protected override void OnDropDownClosed(EventArgs e)
        {
            base.OnDropDownClosed(e);
            // Run after Windows has written the clicked item into the edit box
            if (IsHandleCreated) BeginInvoke((Action)ResolveText);
        }

        protected override void OnEnter(EventArgs e)
        {
            base.OnEnter(e);
            if (IsHandleCreated) BeginInvoke((Action)SelectAll);
        }

        protected override void OnLeave(EventArgs e)
        {
            ResolveText();
            base.OnLeave(e);
        }
    }
}
