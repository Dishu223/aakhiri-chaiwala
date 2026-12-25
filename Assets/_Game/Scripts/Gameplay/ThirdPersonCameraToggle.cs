using UnityEngine;
using UnityEngine.InputSystem;
using ChaiThela.Core;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Press [V] anytime to toggle smoothly between First-Person and Third-Person
    /// over-the-shoulder view showing your stylized Indian Chaiwala vendor character!
    /// </summary>
    public class ThirdPersonCameraToggle : MonoBehaviour
    {
        public static ThirdPersonCameraToggle Instance { get; private set; }

        public Transform CameraPivot;
        public Camera MainCam;
        public bool IsThirdPerson { get; private set; }

        private GameObject _vendorBody;
        private Vector3 _targetLocalPos = Vector3.zero;
        private float _bob;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (MainCam == null) MainCam = GetComponentInChildren<Camera>();
            if (CameraPivot == null && MainCam != null) CameraPivot = MainCam.transform.parent;

            // Build stylized Chaiwala character body shown only in Third-Person!
            _vendorBody = ProceduralMeshFactory.BuildStylizedNpc("Player_VendorAvatar", transform,
                GamePalette.SkinWarmA, GamePalette.KurtaCream, GamePalette.TrousersSlate, GamePalette.HairDark, 0);
            ExpandedUtensilsFoodClothes.AttachVendorClothes(_vendorBody);
            _vendorBody.transform.localPosition = Vector3.zero;
            _vendorBody.SetActive(false);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.vKey.wasPressedThisFrame && (PlayerController.Instance == null || !PlayerController.Instance.IsCursorFree))
            {
                Toggle();
            }

            if (MainCam != null)
            {
                _targetLocalPos = IsThirdPerson ? new Vector3(0.42f, 0.45f, -3.15f) : Vector3.zero;
                MainCam.transform.localPosition = Vector3.Lerp(MainCam.transform.localPosition, _targetLocalPos, Time.deltaTime * 10f);
            }

            if (IsThirdPerson && _vendorBody != null && kb != null)
            {
                bool moving = kb.wKey.isPressed || kb.sKey.isPressed || kb.aKey.isPressed || kb.dKey.isPressed;
                if (moving)
                {
                    _bob += Time.deltaTime * 11f;
                    _vendorBody.transform.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(_bob)) * 0.045f, 0);
                }
                else
                {
                    _vendorBody.transform.localPosition = new Vector3(0, Mathf.Sin(Time.time * 2.2f) * 0.012f, 0);
                }
            }
        }

        public void Toggle()
        {
            IsThirdPerson = !IsThirdPerson;
            if (_vendorBody != null) _vendorBody.SetActive(IsThirdPerson);
            Audio.ProceduralAudioBank.Instance?.PlayClick();
            Domain.EconomyDomain.Instance?.RaiseToast(IsThirdPerson ? "Third-Person View [V]" : "First-Person View [V]", GamePalette.UiBrass);
        }
    }
}
