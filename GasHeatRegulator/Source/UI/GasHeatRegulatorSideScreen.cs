using System;
using System.Globalization;
using PeterHan.PLib.UI;
using TMPro;
using UnityEngine;

namespace GasHeatRegulator
{
    /// <summary>
    /// 气体热量调节器的“控制面板”侧屏（Phase C）。
    ///
    /// 基于 PLib 4.26 的真实 API（已反编译核对）：
    ///   - PPanel：Direction / Alignment / Spacing / Margin / FlexSize / AddChild
    ///   - PLabel：Text / TextStyle / TextAlignment / DynamicSize，构建后其子节点上
    ///     挂着游戏真正的文本控件 LocText（TMPro）——注意：构建完成后改 PLabel.Text
    ///     不会刷新屏幕，必须改 LocText.text！
    ///   - PSliderSingle：MinValue / MaxValue / InitialValue / IntegersOnly / Increment /
    ///                    PreferredLength / OnValueChanged(GameObject, float) /
    ///                    OnRealize(GameObject) / 静态 SetCurrentValue(GameObject, float)
    ///
    /// 工作方式：
    ///   - 当玩家选中“气体热量调节器”建筑时，DetailsScreen 会调用 SetTarget()；
    ///   - 拖动滑条 -> 直接调用组件 SetTargetTemperatureCelsius() 修改目标温度；
    ///   - 面板实时显示目标温度、上次进气温度、上次出气温度与运行状态。
    /// </summary>
    public class GasHeatRegulatorSideScreen : SideScreenContent
    {
        // 与 GasHeatRegulatorComponent 的范围保持一致（开尔文 1K ~ 2000K）
        private const float MIN_TEMP_C = -272f;   // 约 1K
        private const float MAX_TEMP_C = 1726f;   // 约 2000K
        private const float DEFAULT_TEMP_C = 20f; // 默认 20°C

        private GasHeatRegulatorComponent target;

        // UI 元素（由 PLib 构建）
        private GameObject sliderObject;          // 滑条根节点，用于 SetCurrentValue
        private LocText targetTempText;           // 界面上真正显示的文本控件
        private LocText inputTempText;
        private LocText outputTempText;
        private LocText statusText;
        private GameObject inputFieldObject;         // 手动输入框根节点
        private TMP_InputField inputFieldComponent; // 输入框的 TMP 组件（用于程序刷新显示的数值）

        // 防止“程序刷新滑条显示”反过来触发 OnValueChanged 造成递归
        private bool suppressSliderCallback;
        // 控制面板读数刷新节流（每 0.2 秒刷新一次）
        private float refreshTimer;
        private bool built;

        // 侧屏标题（显示在右侧面板标题栏）
        public override string GetTitle()
        {
            return "气体恒温调节器";
        }

        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();

            // --- 主面板：竖直排列 ---
            PPanel panel = new PPanel("GHRPanel")
            {
                Direction = PanelDirection.Vertical,
                Alignment = TextAnchor.UpperLeft,
                Spacing = 6,
                Margin = new RectOffset(6, 6, 6, 6),
                FlexSize = new Vector2(0f, 1f)
            };

            // --- 目标温度文本 ---
            PLabel targetLabel = new PLabel("GHRTargetLabel")
            {
                Text = "目标温度: " + DEFAULT_TEMP_C.ToString("0.0") + " °C",
                TextStyle = PUITuning.Fonts.UIDarkStyle,
                TextAlignment = TextAnchor.MiddleLeft,
                DynamicSize = true,
                FlexSize = new Vector2(1f, 0f)
            };
            targetLabel.AddOnRealize(go => targetTempText = FindLocText(go, targetTempText));
            panel.AddChild(targetLabel);

            // --- 温度滑条：整数摄氏度（-272 ~ 1726 °C） ---
            PSliderSingle slider = new PSliderSingle("GHRTargetSlider")
            {
                IntegersOnly = true,
                MinValue = MIN_TEMP_C,
                MaxValue = MAX_TEMP_C,
                InitialValue = DEFAULT_TEMP_C,
                Increment = 1f,
                PreferredLength = 160f,
                FlexSize = new Vector2(1f, 0f),
                ToolTip = "拖动设置目标气体温度，单位为摄氏度（°C）"
            };
            // 注意：PLib 的 OnValueChanged 是 PUIDelegates.OnSliderChanged(GameObject, float)
            slider.OnValueChanged = OnSliderValueChanged;
            slider.OnRealize += OnSliderRealized;
            panel.AddChild(slider);

            // --- 手动输入整数温度：输入框 + “设定”按钮 ---
            PPanel inputRow = new PPanel("GHRInputRow")
            {
                Direction = PanelDirection.Horizontal,
                Alignment = TextAnchor.MiddleLeft,
                Spacing = 6,
                FlexSize = new Vector2(1f, 0f)
            };

            PLabel inputTip = new PLabel("GHRInputTip")
            {
                Text = "手动输入(°C):",
                TextStyle = PUITuning.Fonts.TextDarkStyle,
                TextAlignment = TextAnchor.MiddleLeft,
                DynamicSize = true
            };
            inputRow.AddChild(inputTip);

            // 注意：FieldType.Integer 的内容校验不允许负号，所以用普通文本 + 自己解析整数
            PTextField inputField = new PTextField("GHRTempInput")
            {
                Text = DEFAULT_TEMP_C.ToString("0"),
                PlaceholderText = "温度",
                Type = PTextField.FieldType.Text,
                MaxLength = 6,
                MinWidth = 56,
                FlexSize = new Vector2(1f, 0f),
                TextStyle = PUITuning.Fonts.TextDarkStyle,
                ToolTip = "输入整数摄氏度（例如 20 或 -25），按回车或点击“设定”生效"
            };
            // 回车 / 失焦时触发（PLib 的 OnTextChanged 实际挂在 onEndEdit 上）
            inputField.OnTextChanged = OnInputFieldChanged;
            inputField.AddOnRealize(OnInputFieldRealized);
            inputRow.AddChild(inputField);

            PButton applyButton = new PButton("GHRApplyButton")
            {
                Text = "设定",
                ToolTip = "把输入框中的整数温度设为目标温度"
            };
            applyButton.SetKleiBlueStyle();
            applyButton.OnClick = OnApplyButtonPressed;
            inputRow.AddChild(applyButton);

            panel.AddChild(inputRow);

            // --- 读数/状态文本 ---
            PLabel inputLabel = new PLabel("GHRInputLabel")
            {
                Text = "上次进气温度: 暂无",
                TextStyle = PUITuning.Fonts.TextDarkStyle,
                TextAlignment = TextAnchor.MiddleLeft,
                DynamicSize = true,
                FlexSize = new Vector2(1f, 0f)
            };
            inputLabel.AddOnRealize(go => inputTempText = FindLocText(go, inputTempText));
            panel.AddChild(inputLabel);

            PLabel outputLabel = new PLabel("GHROutputLabel")
            {
                Text = "上次出气温度: 暂无",
                TextStyle = PUITuning.Fonts.TextDarkStyle,
                TextAlignment = TextAnchor.MiddleLeft,
                DynamicSize = true,
                FlexSize = new Vector2(1f, 0f)
            };
            outputLabel.AddOnRealize(go => outputTempText = FindLocText(go, outputTempText));
            panel.AddChild(outputLabel);

            PLabel statusLabel = new PLabel("GHRStatusLabel")
            {
                Text = "状态: 待机",
                TextStyle = PUITuning.Fonts.TextDarkStyle,
                TextAlignment = TextAnchor.MiddleLeft,
                DynamicSize = true,
                FlexSize = new Vector2(1f, 0f)
            };
            statusLabel.AddOnRealize(go => statusText = FindLocText(go, statusText));
            panel.AddChild(statusLabel);

            // 把 PLib 面板挂到侧屏根节点上（DetailsScreen 会把该 GameObject 当作侧屏内容）
            ContentContainer = panel.AddTo(gameObject, 0);
            built = true;
        }

        /// <summary>
        /// 在 PLib 构建出来的标签节点下找到真正负责渲染文字的 LocText（TMPro.TextMeshProUGUI）。
        /// </summary>
        private static LocText FindLocText(GameObject root, LocText fallback)
        {
            if (root == null)
                return fallback;
            LocText found = root.GetComponentInChildren<LocText>(true);
            return found != null ? found : fallback;
        }

        /// <summary>
        /// 修改一行标签显示的文字（必须改 LocText.text，而不是 PLabel.Text）。
        /// </summary>
        private static void SetLabelText(LocText textControl, string value)
        {
            if (textControl != null && textControl.text != value)
                textControl.text = value;
        }

        /// <summary>
        /// PLib 真正把滑条构建出来后会回调这里，此时才能对滑条调用 SetCurrentValue。
        /// </summary>
        private void OnSliderRealized(GameObject realized)
        {
            sliderObject = realized;
            RefreshAll(true);
        }

        /// <summary>
        /// PLib 把输入框构建出来后回调这里，保存根节点和 TMP_InputField 组件引用。
        /// </summary>
        private void OnInputFieldRealized(GameObject realized)
        {
            inputFieldObject = realized;
            inputFieldComponent = (realized != null) ? realized.GetComponent<TMP_InputField>() : null;
        }

        /// <summary>
        /// 输入框按回车或失去焦点时触发（PLib 将其绑定在 TMP_InputField.onEndEdit 上）。
        /// </summary>
        private void OnInputFieldChanged(GameObject source, string text)
        {
            ApplyTypedTemperature(text);
        }

        /// <summary>
        /// 点击“设定”按钮时触发：读取输入框当前文本并应用。
        /// </summary>
        private void OnApplyButtonPressed(GameObject source)
        {
            if (inputFieldObject == null)
                return;
            ApplyTypedTemperature(PTextField.GetText(inputFieldObject));
        }

        /// <summary>
        /// 解析玩家输入的整数温度（摄氏度）并写入组件；
        /// 非法输入则把输入框恢复为当前目标温度。
        /// </summary>
        private void ApplyTypedTemperature(string raw)
        {
            if (target == null)
                return;

            int typed = 0;
            bool ok = !string.IsNullOrEmpty(raw) &&
                      int.TryParse(raw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out typed);
            if (!ok)
            {
                RefreshInputFieldText();
                return;
            }

            float clamped = Mathf.Clamp(typed, MIN_TEMP_C, MAX_TEMP_C);
            target.SetTargetTemperatureCelsius(clamped);

            RefreshTargetLabel();
            RefreshSliderPosition();
            RefreshInputFieldText();
            RefreshReadouts();
        }

        /// <summary>
        /// 把输入框里显示的文字同步成当前目标温度（整数）。
        /// </summary>
        private void RefreshInputFieldText()
        {
            if (inputFieldObject == null || target == null)
                return;

            string value = Mathf.RoundToInt(target.GetTargetTemperatureCelsius()).ToString();
            if (inputFieldComponent != null)
            {
                if (inputFieldComponent.text != value)
                    inputFieldComponent.text = value;
            }
        }

        /// <summary>
        /// 玩家拖动滑条（或键盘微调）时触发。
        /// </summary>
        private void OnSliderValueChanged(GameObject source, float newValue)
        {
            if (suppressSliderCallback)
                return;

            if (target == null)
                return;

            target.SetTargetTemperatureCelsius(newValue);
            RefreshTargetLabel();
            RefreshInputFieldText();
            RefreshReadouts();
        }

        public override bool IsValidForTarget(GameObject newTarget)
        {
            return newTarget != null && newTarget.GetComponent<GasHeatRegulatorComponent>() != null;
        }

        public override void SetTarget(GameObject newTarget)
        {
            target = (newTarget != null) ? newTarget.GetComponent<GasHeatRegulatorComponent>() : null;
            RefreshAll(true);
        }

        public override void ClearTarget()
        {
            target = null;
            base.ClearTarget();
        }

        /// <summary>
        /// Unity 每帧回调：节流刷新面板上的读数（进气/出气温度、状态）。
        /// </summary>
        private void Update()
        {
            if (!built || target == null)
                return;

            refreshTimer += Time.unscaledDeltaTime;
            if (refreshTimer < 0.2f)
                return;
            refreshTimer = 0f;

            RefreshReadouts();
        }

        private void RefreshAll(bool resetSliderPosition)
        {
            if (!built)
                return;

            RefreshTargetLabel();
            RefreshReadouts();

            if (resetSliderPosition)
                RefreshSliderPosition();

            if (resetSliderPosition)
                RefreshInputFieldText();
        }

        private void RefreshTargetLabel()
        {
            if (target == null)
                return;
            SetLabelText(targetTempText, "目标温度: " + target.GetTargetTemperatureCelsius().ToString("0.0") + " °C");
        }

        /// <summary>
        /// 让滑条显示当前组件里的目标温度（程序设置，不触发 OnValueChanged）。
        /// </summary>
        private void RefreshSliderPosition()
        {
            if (sliderObject == null || target == null)
                return;

            suppressSliderCallback = true;
            try
            {
                PSliderSingle.SetCurrentValue(sliderObject, target.GetTargetTemperatureCelsius());
            }
            finally
            {
                suppressSliderCallback = false;
            }
        }

        private void RefreshReadouts()
        {
            if (target == null)
                return;

            float inC = target.GetCurrentInputTemperatureCelsius();
            float outC = target.GetCurrentOutputTemperatureCelsius();

            SetLabelText(inputTempText, float.IsNaN(inC)
                ? "上次进气温度: 暂无"
                : "上次进气温度: " + inC.ToString("0.0") + " °C");

            SetLabelText(outputTempText, float.IsNaN(outC)
                ? "上次出气温度: 暂无"
                : "上次出气温度: " + outC.ToString("0.0") + " °C");

            SetLabelText(statusText, target.IsRegulating() ? "状态: 正在调节" : "状态: 待机");
        }
    }
}