using System;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace BIG.Unity.Sonity
{
    /// <summary>
    /// Settings UI over BIG.Unity's <see cref="MicrophoneInput"/>: device selection, mode button
    /// (Open / PushToTalk / Off) and an optional live level bar. Never touches the device itself.
    /// </summary>
    [RequireComponent(typeof(TMP_Dropdown))]
    public sealed class MicrophoneDropdown : BaseBehaviour
    {
        [Inject] private MicrophoneInput _microphone;

        [SerializeField, Required] private TMP_Dropdown _dropdown;
        [SerializeField, Header("First option — Auto: the mic of the output headset, else the system default.")] private string _autoDeviceLabel = "Auto";

        #region Microphone mode
        [SerializeField, BoxGroup("Microphone mode"), FormerlySerializedAs("_microphoneEnabled")] private Sprite _modeOpen;
        [SerializeField, BoxGroup("Microphone mode")] private Sprite _modePushToTalk;
        [SerializeField, BoxGroup("Microphone mode"), FormerlySerializedAs("_microphoneDisabled")] private Sprite _modeOff;
        [SerializeField, Required, BoxGroup("Microphone mode"), FormerlySerializedAs("_microphoneStateButton"), Header("Cycles the microphone mode Open → PushToTalk → Off.")]
        private Button _modeButton;
        #endregion

        #region Level
        [SerializeField, FormerlySerializedAs("_showLoudness")] private bool _showLevel;
        [SerializeField, ShowIf("_showLevel"), BoxGroup("Level"), FormerlySerializedAs("_loudnessBar"), Header("Fill-type image showing the microphone level.")]
        private Image _levelBar;
        [SerializeField, ShowIf("_showLevel"), BoxGroup("Level"), FormerlySerializedAs("_loudnessBarSpeed"), Header("Speed at which the level bar follows the input.")]
        private float _levelBarSpeed = 10f;
        [ShowInInspector, ShowIf("_showLevel"), ReadOnly, BoxGroup("Level")]
        private float _currentLevel;
        #endregion

        private string[] _devices = Array.Empty<string>();

        /// <summary> Keeps the device recording while the level bar is visible. </summary>
        private MicrophoneReader _levelReader;

        protected override void OnEnable()
        {
            base.OnEnable();

            PopulateDevices();
            RefreshModeIcon();

            _dropdown.onValueChanged.AddListener(OnDeviceSelected);
            _modeButton.onClick.AddListener(OnModeButton);
            _microphone.Changed += RefreshModeIcon;

            if (_showLevel)
                _levelReader = _microphone.OpenReader();
        }

        protected override void OnDisable()
        {
            _dropdown.onValueChanged.RemoveListener(OnDeviceSelected);
            _modeButton.onClick.RemoveListener(OnModeButton);
            _microphone.Changed -= RefreshModeIcon;

            _levelReader?.Dispose();
            _levelReader = null;

            base.OnDisable();
        }

        private void PopulateDevices()
        {
            _devices = MicrophoneInput.AvailableDevices;

            _dropdown.ClearOptions();
            _dropdown.options.Add(new TMP_Dropdown.OptionData(_autoDeviceLabel));
            foreach (var device in _devices)
                _dropdown.options.Add(new TMP_Dropdown.OptionData(device));

            // Index 0 = default; a saved device that is no longer plugged in also shows as default.
            int selected = Array.IndexOf(_devices, _microphone.Device) + 1;
            _dropdown.SetValueWithoutNotify(selected);
            _dropdown.RefreshShownValue();
        }

        private void OnDeviceSelected(int index)
        {
            _microphone.SetDevice(index == 0 ? MicrophoneInput.AUTO_DEVICE : _devices[index - 1]);
        }

        private void OnModeButton() => _microphone.CycleMode();

        private void RefreshModeIcon()
        {
            _modeButton.image.sprite = _microphone.Mode switch
            {
                MicrophoneMode.Open => _modeOpen,
                MicrophoneMode.PushToTalk => _modePushToTalk,
                _ => _modeOff
            };
        }

        private void Update()
        {
            if (!_showLevel) return;

            float target = _microphone.IsTransmitting ? _microphone.GetLevel() : 0f;
            _currentLevel = Mathf.Lerp(_currentLevel, target, Time.unscaledDeltaTime * _levelBarSpeed);
            _levelBar.fillAmount = _currentLevel;
        }

        private void Reset()
        {
            if (_dropdown == null)
                _dropdown = GetComponent<TMP_Dropdown>();
        }
    }
}
