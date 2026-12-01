using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace EmployeeTimeManagement.Views
{
    // The employee editor was laid out for a small window. On a bigger one it grows to use the
    // room: text, rows and buttons scale up together, each box runs to the edge of its group,
    // and the family contacts sit straight under the fields rather than at the bottom of the
    // screen. On a window no bigger than the design it is left exactly as designed.
    public partial class EmployeesForm
    {
        // The size the editor was designed at: the field columns' width, the height of the
        // fields above the family contacts, and the title and button strip around them.
        private const float DesignedWidth = 889F;
        private const float DesignedFieldsHeight = 330F;
        private const float DesignedTitleHeight = 30F;
        private const float DesignedButtonsHeight = 44F;
        private const float DesignedFamilyButtonsWidth = 120F;

        // The family contacts keep at least their designed height, and nothing grows past
        // this, where text stops getting easier to read and just gets bigger.
        private const float FamilyMinimumHeight = 170F;
        private const float LargestScale = 1.4F;

        // The gap between a box and the right-hand edge of its group.
        private const int FieldRightMargin = 12;

        // Where and how big each control was in the design, and its font as the theme set it,
        // recorded the first time the editor is shown so every resize scales from the same start.
        private readonly Dictionary<Control, Rectangle> designedBounds = new Dictionary<Control, Rectangle>();
        private readonly Dictionary<Control, Font> designedFonts = new Dictionary<Control, Font>();
        private readonly Dictionary<string, Font> scaledFonts = new Dictionary<string, Font>();
        private Font designedFamilyHeaderFont;
        private float shownScale;

        private GroupBox[] FieldGroups()
        {
            return new[] { grpPersonal, grpAddress, grpBank, grpContract, grpSpouse };
        }

        private void ScaleEditorWithWindow()
        {
            pnlEditor.Resize += (sender, e) => ScaleEditor();
            pnlEditor.VisibleChanged += (sender, e) => ScaleEditor();
            Disposed += (sender, e) =>
            {
                foreach (Font font in scaledFonts.Values)
                {
                    font.Dispose();
                }
            };
        }

        private void ScaleEditor()
        {
            if (!pnlEditor.Visible || pnlEditor.ClientSize.Width == 0)
            {
                return;
            }

            if (designedBounds.Count == 0)
            {
                RememberDesign();
            }

            float byWidth = pnlEditor.ClientSize.Width / DesignedWidth;
            float byHeight = (pnlEditor.ClientSize.Height - FamilyMinimumHeight)
                / (DesignedFieldsHeight + DesignedTitleHeight + DesignedButtonsHeight);
            float scale = Math.Max(1F, Math.Min(LargestScale, Math.Min(byWidth, byHeight)));

            pnlEditor.SuspendLayout();
            try
            {
                LayOut(scale);
            }
            finally
            {
                pnlEditor.ResumeLayout(true);
            }

            // The boxes run to the edge of their group, which is only known once the groups
            // have been laid out at their new size.
            StretchFields(scale);
            shownScale = scale;
        }

        private void RememberDesign()
        {
            var scaled = new List<Control> { lblEditorTitle, grpFamily, btnSave, btnCancel, lblEditorStatus, btnAddFamilyRow, btnRemoveFamilyRow, dgvFamily };

            foreach (GroupBox group in FieldGroups())
            {
                scaled.Add(group);
                scaled.AddRange(group.Controls.Cast<Control>());
            }

            foreach (Control control in scaled)
            {
                designedBounds[control] = control.Bounds;
                designedFonts[control] = control.Font;
            }

            designedFamilyHeaderFont = dgvFamily.ColumnHeadersDefaultCellStyle.Font ?? dgvFamily.Font;
        }

        private void LayOut(float scale)
        {
            lblEditorTitle.Font = Scaled(designedFonts[lblEditorTitle], scale);
            lblEditorTitle.Height = Grow(DesignedTitleHeight, scale);

            // The fields take the height they need and the family contacts the rest, so the
            // grid comes up under the fields instead of sitting at the bottom of a tall window.
            tlpEditor.RowStyles[0] = new RowStyle(SizeType.Absolute, DesignedFieldsHeight * scale);
            tlpEditor.RowStyles[1] = new RowStyle(SizeType.Percent, 100F);
            tlpAddressBank.RowStyles[0].Height = 176F * scale;
            tlpContractSpouse.RowStyles[0].Height = 234F * scale;

            foreach (GroupBox group in FieldGroups())
            {
                group.Font = Scaled(designedFonts[group], scale);

                foreach (Control field in group.Controls)
                {
                    Rectangle designed = designedBounds[field];
                    field.Font = Scaled(designedFonts[field], scale);
                    field.Location = new Point(Grow(designed.X, scale), Grow(designed.Y, scale));
                }
            }

            // The family heading grows with the others; its grid and buttons keep their own
            // fonts, set below.
            grpFamily.Font = Scaled(designedFonts[grpFamily], scale);
            dgvFamily.Font = Scaled(designedFonts[dgvFamily], scale);
            dgvFamily.ColumnHeadersDefaultCellStyle.Font = Scaled(designedFamilyHeaderFont, scale);
            dgvFamily.ColumnHeadersHeight = Grow(32, scale);
            dgvFamily.RowTemplate.Height = Grow(26, scale);
            foreach (DataGridViewRow row in dgvFamily.Rows)
            {
                row.Height = dgvFamily.RowTemplate.Height;
            }

            pnlFamilyButtons.Width = Grow(DesignedFamilyButtonsWidth, scale);
            foreach (Button button in new[] { btnAddFamilyRow, btnRemoveFamilyRow })
            {
                Rectangle designed = designedBounds[button];
                button.Font = Scaled(designedFonts[button], scale);
                button.Bounds = new Rectangle(Grow(designed.X, scale), Grow(designed.Y, scale), Grow(designed.Width, scale), Grow(designed.Height, scale));
            }

            // Save and Cancel keep their places at the right of the strip, just bigger.
            pnlEditorButtons.Height = Grow(DesignedButtonsHeight, scale);
            int buttonWidth = Grow(designedBounds[btnCancel].Width, scale);
            int buttonHeight = Grow(designedBounds[btnCancel].Height, scale);
            int top = Grow(designedBounds[btnCancel].Y, scale);
            int cancelLeft = pnlEditorButtons.ClientSize.Width - Grow(14, scale) - buttonWidth;
            int saveLeft = cancelLeft - Grow(6, scale) - buttonWidth;

            btnCancel.Font = Scaled(designedFonts[btnCancel], scale);
            btnSave.Font = Scaled(designedFonts[btnSave], scale);
            btnCancel.Bounds = new Rectangle(cancelLeft, top, buttonWidth, buttonHeight);
            btnSave.Bounds = new Rectangle(saveLeft, top, buttonWidth, buttonHeight);

            lblEditorStatus.Font = Scaled(designedFonts[lblEditorStatus], scale);
            lblEditorStatus.Bounds = new Rectangle(designedBounds[lblEditorStatus].X, top,
                Math.Max(0, saveLeft - designedBounds[lblEditorStatus].X - 6), buttonHeight);
        }

        // Every box, list and date runs to the edge of its group. Bigger text makes the labels
        // wider than the column they were given, so the boxes also start clear of the widest.
        private void StretchFields(float scale)
        {
            foreach (GroupBox group in FieldGroups())
            {
                List<Control> controls = group.Controls.Cast<Control>().ToList();
                int labelsEnd = controls.OfType<Label>().Select(label => label.Right).DefaultIfEmpty(0).Max();

                foreach (Control field in controls)
                {
                    if (field is Label)
                    {
                        continue;
                    }

                    field.Left = Math.Max(field.Left, labelsEnd + Grow(6, scale));
                    field.Width = Math.Max(Grow(60, scale), group.ClientSize.Width - field.Left - FieldRightMargin);
                }
            }
        }

        private static int Grow(float designed, float scale)
        {
            return (int)Math.Round(designed * scale);
        }

        // The designed font at the new size, made once per size and reused.
        private Font Scaled(Font designed, float scale)
        {
            if (scale == 1F)
            {
                return designed;
            }

            float size = (float)Math.Round(designed.Size * scale * 2, MidpointRounding.AwayFromZero) / 2;
            string key = designed.FontFamily.Name + "|" + size + "|" + designed.Style;

            Font font;
            if (!scaledFonts.TryGetValue(key, out font))
            {
                font = new Font(designed.FontFamily, size, designed.Style, designed.Unit);
                scaledFonts[key] = font;
            }

            return font;
        }
    }
}
