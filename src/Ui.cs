using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace DriverNest
{
    /// <summary>
    /// Sistema de diseño DriverNest / AkkuWorld: grafito profundo + esmeralda.
    /// Una sola paleta coherente para toda la ventana (sin azules heredados).
    /// </summary>
    public static class Palette
    {
        // Superficies
        public static readonly SolidColorBrush Bg = Solid("#0C1110");
        public static readonly SolidColorBrush Sidebar = Solid("#0F1615");
        public static readonly SolidColorBrush Surface = Solid("#151E1C");
        public static readonly SolidColorBrush SurfaceAlt = Solid("#111917");
        public static readonly SolidColorBrush SurfaceHover = Solid("#1B2724");
        public static readonly SolidColorBrush Input = Solid("#101715");
        public static readonly SolidColorBrush Border = Solid("#22312C");
        public static readonly SolidColorBrush BorderStrong = Solid("#2E423A");
        public static readonly SolidColorBrush Divider = Solid("#1B2723");

        // Texto
        public static readonly SolidColorBrush TextPrimary = Solid("#EEF5F1");
        public static readonly SolidColorBrush TextSecondary = Solid("#A7B8B1");
        public static readonly SolidColorBrush TextMuted = Solid("#72857E");
        public static readonly SolidColorBrush White = Solid("#FFFFFF");
        public static readonly SolidColorBrush Transparent = Solid("#00000000");

        // Esmeralda AkkuWorld
        public static readonly SolidColorBrush Emerald = Solid("#10B981");
        public static readonly SolidColorBrush EmeraldBright = Solid("#34D399");
        public static readonly SolidColorBrush EmeraldDeep = Solid("#047857");
        public static readonly SolidColorBrush EmeraldSoftBg = Solid("#122B22");
        public static readonly SolidColorBrush EmeraldSoftBorder = Solid("#1E4A3A");
        public static readonly SolidColorBrush OnEmerald = Solid("#04150E");

        // Estados
        public static readonly SolidColorBrush Amber = Solid("#FBBF24");
        public static readonly SolidColorBrush AmberSoftBg = Solid("#2A2110");
        public static readonly SolidColorBrush AmberSoftBorder = Solid("#4A3A16");
        public static readonly SolidColorBrush Rose = Solid("#FB7185");
        public static readonly SolidColorBrush Sky = Solid("#38BDF8");
        public static readonly SolidColorBrush SkySoftBg = Solid("#10222E");
        public static readonly SolidColorBrush SkySoftBorder = Solid("#1D3E52");

        public static readonly LinearGradientBrush WindowBackground =
            Gradient(PaletteColor("#101715"), PaletteColor("#0A0F0E"), 90);
        public static readonly LinearGradientBrush HeroBackground =
            Gradient(PaletteColor("#17352B"), PaletteColor("#101E1A"), 115);
        public static readonly LinearGradientBrush PrimaryGradient =
            Gradient(PaletteColor("#34D399"), PaletteColor("#059669"), 90);
        public static readonly LinearGradientBrush PrimaryGradientHover =
            Gradient(PaletteColor("#6EE7B7"), PaletteColor("#10B981"), 90);
        public static readonly LinearGradientBrush PrimaryGradientPressed =
            Gradient(PaletteColor("#059669"), PaletteColor("#047857"), 90);
        public static readonly LinearGradientBrush LogoRing =
            Gradient(PaletteColor("#34D399"), PaletteColor("#0F766E"), 120);

        public static readonly DropShadowEffect CardShadow = Glow(PaletteColor("#000000"), 0.35, 18, 4);
        public static readonly DropShadowEffect PrimaryGlow = Glow(PaletteColor("#059669"), 0.45, 22, 4);
        public static readonly DropShadowEffect SoftShadow = Glow(PaletteColor("#000000"), 0.30, 10, 2);

        public static SolidColorBrush Solid(string hex)
        {
            var brush = new SolidColorBrush(PaletteColor(hex));
            brush.Freeze();
            return brush;
        }

        public static Color PaletteColor(string hex)
        {
            return (Color)ColorConverter.ConvertFromString(hex);
        }

        public static LinearGradientBrush Gradient(Color from, Color to, double angle)
        {
            var brush = new LinearGradientBrush();
            brush.StartPoint = new Point(0.5 - Math.Cos(angle * Math.PI / 180.0) / 2.0,
                                         0.5 - Math.Sin(angle * Math.PI / 180.0) / 2.0);
            brush.EndPoint = new Point(0.5 + Math.Cos(angle * Math.PI / 180.0) / 2.0,
                                       0.5 + Math.Sin(angle * Math.PI / 180.0) / 2.0);
            brush.GradientStops.Add(new GradientStop(from, 0));
            brush.GradientStops.Add(new GradientStop(to, 1));
            brush.Freeze();
            return brush;
        }

        private static DropShadowEffect Glow(Color color, double opacity, double blur, double depth)
        {
            var fx = new DropShadowEffect();
            fx.Color = color;
            fx.Opacity = opacity;
            fx.BlurRadius = blur;
            fx.ShadowDepth = depth;
            fx.Direction = 270;
            fx.RenderingBias = RenderingBias.Performance;
            fx.Freeze();
            return fx;
        }
    }

    public static class Ui
    {
        public static readonly FontFamily FontBody = new FontFamily("Segoe UI Variable Text, Segoe UI");
        public static readonly FontFamily FontDisplay = new FontFamily("Segoe UI Variable Display, Segoe UI");
        public static readonly FontFamily FontIcons = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");

        // ---------- Plantillas ----------

        public static readonly ControlTemplate ButtonTemplate = Ui.LoadTemplate(
            "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>" +
            "  <Border Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' Padding='{TemplateBinding Padding}' CornerRadius='10' SnapsToDevicePixels='True'>" +
            "    <ContentPresenter RecognizesAccessKey='True' HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='Center'/>" +
            "  </Border>" +
            "</ControlTemplate>");

        public static readonly ControlTemplate CheckBoxTemplate = Ui.LoadTemplate(
            "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='CheckBox'>" +
            "  <Grid Background='Transparent' Width='26' Height='26'>" +
            "    <Border x:Name='Box' Width='21' Height='21' CornerRadius='6' Background='#0C1211' BorderBrush='#3A5047' BorderThickness='1.5' SnapsToDevicePixels='True'/>" +
            "    <Path x:Name='Mark' Width='11' Height='8' Stretch='Fill' Data='M 1,4.1 L 4.1,7.2 L 10,1' Stroke='#04150E' StrokeThickness='2.2' StrokeStartLineCap='Round' StrokeEndLineCap='Round' StrokeLineJoin='Round' Visibility='Collapsed' HorizontalAlignment='Center' VerticalAlignment='Center' Margin='0,0,0,1'/>" +
            "  </Grid>" +
            "  <ControlTemplate.Triggers>" +
            "    <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Box' Property='BorderBrush' Value='#34D399'/></Trigger>" +
            "    <Trigger Property='IsChecked' Value='True'><Setter TargetName='Box' Property='Background' Value='#34D399'/><Setter TargetName='Box' Property='BorderBrush' Value='#34D399'/><Setter TargetName='Mark' Property='Visibility' Value='Visible'/></Trigger>" +
            "    <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.4'/></Trigger>" +
            "  </ControlTemplate.Triggers>" +
            "</ControlTemplate>");

        public static readonly ControlTemplate ComboTemplate = Ui.LoadTemplate(
            "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ComboBox'>" +
            "  <Grid SnapsToDevicePixels='True'>" +
            "    <Border x:Name='Root' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='10'/>" +
            "    <ToggleButton Focusable='False' ClickMode='Press' IsChecked='{Binding Path=IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'>" +
            "      <ToggleButton.Template><ControlTemplate TargetType='ToggleButton'><Border Background='Transparent'/></ControlTemplate></ToggleButton.Template>" +
            "    </ToggleButton>" +
            "    <ContentPresenter IsHitTestVisible='False' Content='{TemplateBinding SelectionBoxItem}' ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}' Margin='13,0,30,0' VerticalAlignment='Center' HorizontalAlignment='Left'/>" +
            "    <Path x:Name='Chevron' IsHitTestVisible='False' Data='M 0,0 L 4.5,4.5 L 9,0' Stroke='#72857E' StrokeThickness='1.6' StrokeStartLineCap='Round' StrokeEndLineCap='Round' StrokeLineJoin='Round' HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,1,13,0'/>" +
            "    <Popup x:Name='PART_Popup' Placement='Bottom' IsOpen='{TemplateBinding IsDropDownOpen}' AllowsTransparency='True' Focusable='False' PopupAnimation='Fade'>" +
            "      <Border Margin='0,6,0,8' MinWidth='{Binding ActualWidth, RelativeSource={RelativeSource TemplatedParent}}' Background='#16211E' BorderBrush='#2E423A' BorderThickness='1' CornerRadius='10' Padding='4' SnapsToDevicePixels='True'>" +
            "        <Border.Effect><DropShadowEffect Color='#000000' Opacity='0.5' BlurRadius='18' ShadowDepth='5' Direction='270'/></Border.Effect>" +
            "        <ScrollViewer MaxHeight='{TemplateBinding MaxDropDownHeight}' SnapsToDevicePixels='True'><ItemsPresenter KeyboardNavigation.DirectionalNavigation='Contained'/></ScrollViewer>" +
            "      </Border>" +
            "    </Popup>" +
            "  </Grid>" +
            "  <ControlTemplate.Triggers>" +
            "    <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Root' Property='BorderBrush' Value='#3A5047'/><Setter TargetName='Chevron' Property='Stroke' Value='#EEF5F1'/></Trigger>" +
            "    <Trigger Property='IsDropDownOpen' Value='True'><Setter TargetName='Root' Property='BorderBrush' Value='#10B981'/><Setter TargetName='Chevron' Property='Stroke' Value='#34D399'/></Trigger>" +
            "  </ControlTemplate.Triggers>" +
            "</ControlTemplate>");

        public static readonly Style ComboItemStyle = LoadStyle(
            "<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ComboBoxItem'>" +
            "  <Setter Property='Foreground' Value='#EEF5F1'/>" +
            "  <Setter Property='FontFamily' Value='Segoe UI Variable Text, Segoe UI'/>" +
            "  <Setter Property='FontSize' Value='13'/>" +
            "  <Setter Property='Padding' Value='11,8,11,8'/>" +
            "  <Setter Property='Cursor' Value='Hand'/>" +
            "  <Setter Property='FocusVisualStyle' Value='{x:Null}'/>" +
            "  <Setter Property='Template'><Setter.Value>" +
            "    <ControlTemplate TargetType='ComboBoxItem'>" +
            "      <Border x:Name='ItemRoot' Background='Transparent' BorderBrush='Transparent' BorderThickness='1' CornerRadius='7' Margin='1' Padding='{TemplateBinding Padding}' SnapsToDevicePixels='True'>" +
            "        <ContentPresenter HorizontalAlignment='Left' VerticalAlignment='Center'/>" +
            "      </Border>" +
            "      <ControlTemplate.Triggers>" +
            "        <Trigger Property='IsHighlighted' Value='True'><Setter TargetName='ItemRoot' Property='Background' Value='#1E2E29'/></Trigger>" +
            "        <Trigger Property='IsSelected' Value='True'><Setter TargetName='ItemRoot' Property='Background' Value='#123528'/><Setter TargetName='ItemRoot' Property='BorderBrush' Value='#1E4A3A'/></Trigger>" +
            "      </ControlTemplate.Triggers>" +
            "    </ControlTemplate>" +
            "  </Setter.Value></Setter>" +
            "</Style>");

        public static readonly Style ScrollBarStyle = LoadStyle(
            "<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ScrollBar'>" +
            "  <Setter Property='Background' Value='Transparent'/>" +
            "  <Setter Property='Width' Value='10'/>" +
            "  <Setter Property='MinWidth' Value='10'/>" +
            "  <Setter Property='Template'><Setter.Value>" +
            "    <ControlTemplate TargetType='ScrollBar'>" +
            "      <Grid Background='Transparent' Width='10'>" +
            "        <Track x:Name='PART_Track' IsDirectionReversed='True' Focusable='False'>" +
            "          <Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Focusable='False' Opacity='0' IsTabStop='False'/></Track.DecreaseRepeatButton>" +
            "          <Track.Thumb><Thumb MinHeight='30' Focusable='False'><Thumb.Template>" +
            "            <ControlTemplate TargetType='Thumb'>" +
            "              <Border x:Name='ThumbBorder' Background='#2C3E37' CornerRadius='5' Margin='2,2,2,2'/>" +
            "              <ControlTemplate.Triggers>" +
            "                <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='ThumbBorder' Property='Background' Value='#3E584D'/></Trigger>" +
            "                <Trigger Property='IsDragging' Value='True'><Setter TargetName='ThumbBorder' Property='Background' Value='#10B981'/></Trigger>" +
            "              </ControlTemplate.Triggers>" +
            "            </ControlTemplate>" +
            "          </Thumb.Template></Thumb></Track.Thumb>" +
            "          <Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Focusable='False' Opacity='0' IsTabStop='False'/></Track.IncreaseRepeatButton>" +
            "        </Track>" +
            "      </Grid>" +
            "    </ControlTemplate>" +
            "  </Setter.Value></Setter>" +
            "</Style>");

        public static readonly Style GridHeaderStyle = LoadStyle(
            "<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='DataGridColumnHeader'>" +
            "  <Setter Property='Background' Value='#131C1A'/>" +
            "  <Setter Property='Foreground' Value='#8FA69D'/>" +
            "  <Setter Property='FontFamily' Value='Segoe UI Variable Text, Segoe UI'/>" +
            "  <Setter Property='FontSize' Value='11.5'/>" +
            "  <Setter Property='FontWeight' Value='SemiBold'/>" +
            "  <Setter Property='Padding' Value='14,11,10,11'/>" +
            "  <Setter Property='BorderBrush' Value='#22312C'/>" +
            "  <Setter Property='BorderThickness' Value='0,0,0,1'/>" +
            "  <Setter Property='HorizontalContentAlignment' Value='Left'/>" +
            "  <Setter Property='SeparatorBrush' Value='#22312C'/>" +
            "</Style>");

        public static readonly Style GridCellStyle = LoadStyle(
            "<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='DataGridCell'>" +
            "  <Setter Property='Padding' Value='14,0,10,0'/>" +
            "  <Setter Property='BorderThickness' Value='0'/>" +
            "  <Setter Property='VerticalContentAlignment' Value='Center'/>" +
            "  <Setter Property='FocusVisualStyle' Value='{x:Null}'/>" +
            "  <Style.Triggers>" +
            "    <Trigger Property='IsSelected' Value='True'>" +
            "      <Setter Property='Background' Value='#123528'/>" +
            "      <Setter Property='Foreground' Value='#EEF5F1'/>" +
            "    </Trigger>" +
            "  </Style.Triggers>" +
            "</Style>");

        public static readonly Style GridRowStyle = LoadStyle(
            "<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='DataGridRow'>" +
            "  <Setter Property='MinHeight' Value='38'/>" +
            "  <Style.Triggers>" +
            "    <Trigger Property='IsMouseOver' Value='True'><Setter Property='Background' Value='#182420'/></Trigger>" +
            "    <Trigger Property='IsSelected' Value='True'><Setter Property='Background' Value='#123528'/></Trigger>" +
            "  </Style.Triggers>" +
            "</Style>");

        public static readonly Style ListItemStyle = LoadStyle(
            "<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ListBoxItem'>" +
            "  <Setter Property='Padding' Value='0'/>" +
            "  <Setter Property='Margin' Value='0,0,0,10'/>" +
            "  <Setter Property='FocusVisualStyle' Value='{x:Null}'/>" +
            "  <Setter Property='Template'><Setter.Value>" +
            "    <ControlTemplate TargetType='ListBoxItem'>" +
            "      <ContentPresenter HorizontalAlignment='Stretch'/>" +
            "    </ControlTemplate>" +
            "  </Setter.Value></Setter>" +
            "</Style>");

        internal static ControlTemplate LoadTemplate(string xaml)
        {
            var template = (ControlTemplate)XamlReader.Parse(xaml);
            template.Seal();
            return template;
        }

        private static Style LoadStyle(string xaml)
        {
            var style = (Style)XamlReader.Parse(xaml);
            style.Seal();
            return style;
        }

        // ---------- Fábricas ----------

        public static TextBlock Text(string text, double size, Brush foreground, bool semiBold)
        {
            var tb = new TextBlock();
            tb.Text = text ?? "";
            tb.FontSize = size;
            tb.Foreground = foreground;
            tb.FontFamily = FontBody;
            tb.FontWeight = semiBold ? FontWeights.SemiBold : FontWeights.Normal;
            tb.VerticalAlignment = VerticalAlignment.Center;
            return tb;
        }

        public static TextBlock Icon(string glyph, double size, Brush foreground)
        {
            var tb = new TextBlock();
            tb.Text = glyph ?? "";
            tb.FontFamily = FontIcons;
            tb.FontSize = size;
            tb.Foreground = foreground;
            tb.VerticalAlignment = VerticalAlignment.Center;
            tb.HorizontalAlignment = HorizontalAlignment.Center;
            tb.TextAlignment = TextAlignment.Center;
            return tb;
        }

        /// <summary>Tarjeta redondeada con borde suave y sombra discreta.</summary>
        public static Border Card(UIElement child, double padding)
        {
            var card = new Border();
            card.Background = Palette.Surface;
            card.BorderBrush = Palette.Border;
            card.BorderThickness = new Thickness(1);
            card.CornerRadius = new CornerRadius(14);
            card.Padding = new Thickness(padding);
            card.Effect = Palette.SoftShadow;
            card.Child = child;
            return card;
        }

        /// <summary>Pastilla/etiqueta de estado (Recomendada, Opcional, BETA…).</summary>
        public static Border Badge(TextBlock label, Brush bg, Brush border)
        {
            var badge = new Border();
            badge.Background = bg;
            badge.BorderBrush = border;
            badge.BorderThickness = new Thickness(1);
            badge.CornerRadius = new CornerRadius(999);
            badge.Padding = new Thickness(10, 3, 10, 4);
            badge.VerticalAlignment = VerticalAlignment.Center;
            badge.Child = label;
            return badge;
        }

        /// <summary>Círculo con icono, para cabeceras de tarjeta y estados vacíos.</summary>
        public static Border IconCircle(string glyph, double diameter, Brush bg, Brush border, Brush fg)
        {
            var circle = new Border();
            circle.Width = diameter;
            circle.Height = diameter;
            circle.CornerRadius = new CornerRadius(diameter / 2.0);
            circle.Background = bg;
            circle.BorderBrush = border;
            circle.BorderThickness = new Thickness(1);
            circle.Child = Icon(glyph, diameter * 0.42, fg);
            return circle;
        }

        public static ComboBox Combo(double width, double height)
        {
            var box = new ComboBox();
            box.Width = width;
            box.Height = height;
            box.FontSize = 13;
            box.FontFamily = FontBody;
            box.Background = Palette.Input;
            box.BorderBrush = Palette.BorderStrong;
            box.BorderThickness = new Thickness(1);
            box.Foreground = Palette.TextPrimary;
            box.Template = ComboTemplate;
            box.ItemContainerStyle = ComboItemStyle;
            box.Cursor = Cursors.Hand;
            box.VerticalAlignment = VerticalAlignment.Center;
            return box;
        }

        public static void ApplyScrollBars(DependencyObject root)
        {
            // Los estilos de scrollbar se aplican por recurso en la ventana;
            // este método existe para dejar el punto de extensión claro.
        }
    }

    public enum ButtonKind
    {
        Primary,
        Secondary,
        Tinted,
        Ghost
    }

    /// <summary>Botón plano redondeado con icono opcional y estados propios.</summary>
    public class ModernButton : Button
    {
        private readonly ButtonKind _kind;
        private TextBlock _label;
        private TextBlock _icon;
        private string _text;
        private string _glyph;
        private bool _hover;
        private bool _pressed;
        private bool _highlighted;

        public ModernButton(string text, string glyph, ButtonKind kind)
        {
            _text = text ?? "";
            _glyph = glyph ?? "";
            _kind = kind;
            Template = Ui.ButtonTemplate;
            Cursor = Cursors.Hand;
            SnapsToDevicePixels = true;
            FocusVisualStyle = null;
            BorderThickness = new Thickness(1);
            FontFamily = Ui.FontBody;
            FontWeight = FontWeights.SemiBold;
            BuildContent();
            MouseEnter += delegate { if (IsEnabled) { _hover = true; Apply(); } };
            MouseLeave += delegate { _hover = false; _pressed = false; Apply(); };
            PreviewMouseLeftButtonDown += delegate { if (IsEnabled) { _pressed = true; Apply(); } };
            PreviewMouseLeftButtonUp += delegate { _pressed = false; Apply(); };
            LostMouseCapture += delegate { _pressed = false; Apply(); };
            IsEnabledChanged += delegate { if (!IsEnabled) { _hover = false; _pressed = false; } Apply(); };
            Apply();
        }

        /// <summary>Segmento seleccionado (selector de idioma): fondo esmeralda fijo.</summary>
        public void SetHighlighted(bool highlighted)
        {
            _highlighted = highlighted;
            Apply();
        }

        public void SetButtonText(string text)
        {
            _text = text ?? "";
            BuildContent();
            Apply();
        }

        private void BuildContent()
        {
            var panel = new StackPanel();
            panel.Orientation = Orientation.Horizontal;
            panel.VerticalAlignment = VerticalAlignment.Center;
            panel.HorizontalAlignment = HorizontalAlignment.Center;
            _icon = null;
            _label = null;
            if (_glyph.Length > 0)
            {
                _icon = Ui.Icon(_glyph, Math.Max(13, FontSize + 2), Palette.TextPrimary);
                _icon.Margin = new Thickness(0, 0, _text.Length > 0 ? 9 : 0, 0);
                panel.Children.Add(_icon);
            }
            if (_text.Length > 0)
            {
                _label = Ui.Text(_text, FontSize, Palette.TextPrimary, true);
                _label.FontWeight = FontWeight;
                panel.Children.Add(_label);
            }
            Content = panel;
        }

        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (e.Property == FontSizeProperty || e.Property == FontWeightProperty)
            {
                if (_label != null) { _label.FontSize = FontSize; _label.FontWeight = FontWeight; }
                if (_icon != null) _icon.FontSize = Math.Max(13, FontSize + 2);
            }
        }

        private void Apply()
        {
            Brush fg;
            if (!IsEnabled)
            {
                Background = Palette.Solid("#171F1D");
                BorderBrush = Palette.Border;
                fg = Palette.Solid("#55665F");
                Effect = null;
            }
            else if (_kind == ButtonKind.Primary)
            {
                Background = _pressed ? Palette.PrimaryGradientPressed
                           : _hover ? Palette.PrimaryGradientHover
                           : Palette.PrimaryGradient;
                BorderBrush = _hover ? Palette.EmeraldBright : Palette.EmeraldDeep;
                fg = Palette.OnEmerald;
                Effect = _hover ? Palette.PrimaryGlow : null;
            }
            else if (_kind == ButtonKind.Tinted)
            {
                Background = _pressed ? Palette.Solid("#0F2A20")
                           : _hover ? Palette.Solid("#173A2D")
                           : Palette.EmeraldSoftBg;
                BorderBrush = _hover ? Palette.Emerald : Palette.EmeraldSoftBorder;
                fg = Palette.EmeraldBright;
                Effect = null;
            }
            else if (_kind == ButtonKind.Ghost)
            {
                if (_highlighted)
                {
                    Background = _hover ? Palette.PrimaryGradientHover : Palette.PrimaryGradient;
                    BorderBrush = Palette.Transparent;
                    fg = Palette.OnEmerald;
                }
                else
                {
                    Background = _pressed ? Palette.Solid("#121B19")
                               : _hover ? Palette.SurfaceHover
                               : Palette.Transparent;
                    BorderBrush = Palette.Transparent;
                    fg = _hover ? Palette.TextPrimary : Palette.TextSecondary;
                }
                Effect = null;
            }
            else // Secondary
            {
                Background = _pressed ? Palette.Solid("#131C1A")
                           : _hover ? Palette.SurfaceHover
                           : Palette.Surface;
                BorderBrush = _hover ? Palette.BorderStrong : Palette.Border;
                fg = Palette.TextPrimary;
                Effect = Palette.SoftShadow;
            }
            if (_label != null) _label.Foreground = fg;
            if (_icon != null) _icon.Foreground = fg;
        }
    }

    /// <summary>
    /// Elemento de navegación lateral: número de paso o icono, título y
    /// descripción corta. Estado activo con fondo esmeralda suave.
    /// </summary>
    public class NavItem : Button
    {
        private readonly Border _root;
        private readonly Border _stepBadge;
        private readonly TextBlock _stepText;
        private readonly TextBlock _title;
        private readonly TextBlock _subtitle;
        private bool _active;
        private bool _hover;

        public NavItem(string step, string title, string subtitle)
        {
            Template = Ui.ButtonTemplate;
            Cursor = Cursors.Hand;
            FocusVisualStyle = null;
            Background = Palette.Transparent;
            BorderBrush = Palette.Transparent;
            BorderThickness = new Thickness(1);
            Padding = new Thickness(12, 10, 12, 10);
            HorizontalContentAlignment = HorizontalAlignment.Stretch;
            Margin = new Thickness(0, 0, 0, 6);

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _stepBadge = new Border();
            _stepBadge.Width = 30;
            _stepBadge.Height = 30;
            _stepBadge.CornerRadius = new CornerRadius(9);
            _stepBadge.Margin = new Thickness(0, 0, 12, 0);
            _stepBadge.VerticalAlignment = VerticalAlignment.Center;
            _stepText = Ui.Text(step, 13, Palette.TextSecondary, true);
            _stepText.HorizontalAlignment = HorizontalAlignment.Center;
            _stepBadge.Child = _stepText;
            Grid.SetColumn(_stepBadge, 0);
            grid.Children.Add(_stepBadge);

            var texts = new StackPanel();
            texts.VerticalAlignment = VerticalAlignment.Center;
            _title = Ui.Text(title, 14, Palette.TextSecondary, true);
            _subtitle = Ui.Text(subtitle, 11.5, Palette.TextMuted, false);
            _subtitle.Margin = new Thickness(0, 1, 0, 0);
            _subtitle.TextWrapping = TextWrapping.Wrap;
            texts.Children.Add(_title);
            texts.Children.Add(_subtitle);
            Grid.SetColumn(texts, 1);
            grid.Children.Add(texts);

            _root = new Border();
            _root.Child = grid;
            Content = _root;

            MouseEnter += delegate { _hover = true; Apply(); };
            MouseLeave += delegate { _hover = false; Apply(); };
            Apply();
        }

        public void SetTexts(string title, string subtitle)
        {
            _title.Text = title;
            _subtitle.Text = subtitle;
        }

        public void SetActive(bool active)
        {
            _active = active;
            Apply();
        }

        private void Apply()
        {
            if (_active)
            {
                Background = Palette.EmeraldSoftBg;
                BorderBrush = Palette.EmeraldSoftBorder;
                _stepBadge.Background = Palette.PrimaryGradient;
                _stepText.Foreground = Palette.OnEmerald;
                _title.Foreground = Palette.TextPrimary;
                _subtitle.Foreground = Palette.TextSecondary;
            }
            else
            {
                Background = _hover ? Palette.SurfaceHover : Palette.Transparent;
                BorderBrush = Palette.Transparent;
                _stepBadge.Background = Palette.Solid("#1A2522");
                _stepText.Foreground = _hover ? Palette.EmeraldBright : Palette.TextMuted;
                _title.Foreground = _hover ? Palette.TextPrimary : Palette.TextSecondary;
                _subtitle.Foreground = Palette.TextMuted;
            }
        }
    }


    /// <summary>Interruptor encendido/apagado estilo AkkuWorld.</summary>
    public class ToggleSwitch : Button
    {
        private readonly Border _track;
        private readonly Border _knob;
        private bool _on = true;

        public event Action<bool> Toggled;

        public bool IsOn
        {
            get { return _on; }
            set { _on = value; Refresh(); }
        }

        public ToggleSwitch()
        {
            Width = 42;
            Height = 24;
            Padding = new Thickness(0);
            Background = Palette.Transparent;
            BorderThickness = new Thickness(0);
            Cursor = Cursors.Hand;
            Focusable = true;
            Template = Ui.LoadTemplate(
                "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>" +
                "  <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>" +
                "</ControlTemplate>");
            _knob = new Border();
            _knob.Width = 18;
            _knob.Height = 18;
            _knob.CornerRadius = new CornerRadius(9);
            _knob.Background = Palette.White;
            _knob.HorizontalAlignment = HorizontalAlignment.Right;
            _knob.Margin = new Thickness(0, 0, 3, 0);
            _knob.Effect = Palette.SoftShadow;
            _track = new Border();
            _track.Width = 42;
            _track.Height = 24;
            _track.CornerRadius = new CornerRadius(12);
            _track.BorderThickness = new Thickness(1);
            _track.Child = _knob;
            Content = _track;
            Click += delegate
            {
                IsOn = !_on;
                Action<bool> handler = Toggled;
                if (handler != null) handler(_on);
            };
            Refresh();
        }

        private void Refresh()
        {
            _track.Background = _on ? Palette.Emerald : Palette.Input;
            _track.BorderBrush = _on ? Palette.Emerald : Palette.BorderStrong;
            _knob.HorizontalAlignment = _on ? HorizontalAlignment.Right : HorizontalAlignment.Left;
            _knob.Margin = _on ? new Thickness(0, 0, 3, 0) : new Thickness(3, 0, 0, 0);
            Opacity = IsEnabled ? 1.0 : 0.45;
        }

        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (e.Property == IsEnabledProperty) Refresh();
        }
    }

    /// <summary>Selector segmentado ES | EN para cambiar idioma sin salir de la app.</summary>
    public class LanguageToggle : Border
    {
        private readonly ModernButton _es;
        private readonly ModernButton _en;

        public event Action<bool> Changed;

        public LanguageToggle()
        {
            Background = Palette.Input;
            BorderBrush = Palette.BorderStrong;
            BorderThickness = new Thickness(1);
            CornerRadius = new CornerRadius(10);
            Padding = new Thickness(3);
            VerticalAlignment = VerticalAlignment.Center;

            var panel = new StackPanel();
            panel.Orientation = Orientation.Horizontal;
            _es = Segment("ES");
            _en = Segment("EN");
            _es.Click += delegate { Select(false); };
            _en.Click += delegate { Select(true); };
            panel.Children.Add(_es);
            panel.Children.Add(_en);
            Child = panel;
            Refresh();
        }

        private ModernButton Segment(string text)
        {
            var b = new ModernButton(text, "", ButtonKind.Ghost);
            b.Height = 30;
            b.MinWidth = 46;
            b.Padding = new Thickness(10, 0, 10, 0);
            b.FontSize = 12.5;
            return b;
        }

        private void Select(bool english)
        {
            if (english == L.English) { Refresh(); return; }
            Action<bool> handler = Changed;
            if (handler != null) handler(english);
            Refresh();
        }

        public void Refresh()
        {
            StyleSegment(_es, !L.English);
            StyleSegment(_en, L.English);
        }

        private void StyleSegment(ModernButton button, bool selected)
        {
            button.SetHighlighted(selected);
        }
    }
}
