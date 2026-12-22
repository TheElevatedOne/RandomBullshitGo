using RoR2;
using RoR2.UI;
using UnityEngine;

namespace RandomBullshitGo
{
    // The shrine's panel has one row that fits 5 icons; anything past that wraps onto the text below it.
    // Shrinks the icons so all the options fit in that row. Purely local, so it only needs the mod on that client.
    internal static class PickerPanelLayout
    {
        // Width of the panel's icon row in the prefab, for when the UI hasn't been laid out yet.
        private const float DefaultRowWidth = 431f;

        internal static void SetPickupOptions(On.RoR2.UI.PickupPickerPanel.orig_SetPickupOptions orig, PickupPickerPanel self, PickupPickerController.Option[] options)
        {
            if (options.Length > self.maxColumnCount && self.name.StartsWith("FragmentPotentialPickerPanel"))
            {
                var grid = self.gridlayoutGroup;
                float rowWidth = self.buttonContainer.rect.width > 0f ? self.buttonContainer.rect.width : DefaultRowWidth;
                float available = rowWidth - grid.padding.horizontal - grid.spacing.x * (options.Length - 1);
                float size = Mathf.Min(grid.cellSize.x, Mathf.Floor(available / options.Length));
                if (size > 0f)
                {
                    self.maxColumnCount = options.Length;
                    grid.constraintCount = options.Length;
                    grid.cellSize = new Vector2(size, size);
                }
            }
            orig(self, options);
        }
    }
}
