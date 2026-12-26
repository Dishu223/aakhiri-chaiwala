using UnityEngine;
using ChaiThela.Domain;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Visually decreases the liquid top inside Milk / Water jugs live as stock drops!
    /// </summary>
    public class LiquidJugVisual : MonoBehaviour
    {
        public IngredientId Ingredient = IngredientId.Milk;
        public Transform LiquidTop;
        public int MaxDisplayStock = 12;
        public float MinY = 0.03f;
        public float MaxY = 0.18f;

        private void Start()
        {
            if (EconomyDomain.Instance != null)
                EconomyDomain.Instance.OnEconomyChanged += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (EconomyDomain.Instance != null)
                EconomyDomain.Instance.OnEconomyChanged -= Refresh;
        }

        public void Refresh()
        {
            if (LiquidTop == null || EconomyDomain.Instance == null) return;
            // Blender FBX jugs (closed blue camper & sculpted ceramic/steel milk jug) don't need the old primitive disc!
            if (transform.Find(Core.BlenderAssetIntegrator.VisualContainerName) != null)
            {
                LiquidTop.gameObject.SetActive(false);
                return;
            }
            if (Ingredient == IngredientId.Water)
            {
                LiquidTop.gameObject.SetActive(true);
                LiquidTop.localPosition = new Vector3(0f, MaxY, 0f);
                return;
            }
            int qty = EconomyDomain.Instance.GetStock(Ingredient);
            LiquidTop.gameObject.SetActive(qty > 0);
            float t = Mathf.Clamp01((float)qty / Mathf.Max(1, MaxDisplayStock));
            LiquidTop.localPosition = new Vector3(0f, Mathf.Lerp(MinY, MaxY, t), 0f);
        }
    }
}
