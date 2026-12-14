"""Tests of the L1 token checks. Run: python -m unittest discover -s tools/ui"""
import json
import unittest

import check_tokens as ct


class Literals(unittest.TestCase):
    def snippets(self, name, text):
        return [snippet for _, _, snippet in ct.find_literals(name, text)]

    def test_xaml_literals_are_found(self):
        text = (
            '<Border Background="#FF0000" Margin="8,0" BorderBrush="Red" FontFamily="Arial"/>\n'
            '<Setter Property="Padding" Value="12"/>')
        self.assertCountEqual(
            self.snippets("A.xaml", text),
            ["#FF0000", "Red", 'Margin="8,0"', 'Property="Padding" Value="12"', 'FontFamily="Arial"'])

    def test_keys_zero_transparent_and_comments_are_allowed(self):
        text = (
            '<Border Margin="0" Padding="{StaticResource Pad.Card}" Background="Transparent" Width="Auto"/>\n'
            '<!-- Margin="8" -->')
        self.assertEqual(self.snippets("A.xaml", text), [])

    def test_csharp_literals_are_found(self):
        text = (
            "x.Margin = new Thickness(0, 8, 0, 0);\n"
            "x.Height = 8;\n"
            "x.Foreground = Brushes.Red;\n"
            "var timer = TimeSpan.FromMilliseconds(50);\n"
            "var fade = new DoubleAnimation(1, TimeSpan.FromMilliseconds(120));")
        self.assertEqual(
            self.snippets("A.cs", text),
            ["new Thickness(0, 8, 0, 0)", "Height = 8", "Brushes.Red", "TimeSpan.FromMilliseconds(120)"])

    def test_only_literals_above_the_baseline_fail(self):
        scan = {"src/A.xaml": ct.find_literals("A.xaml", '<A Margin="8"/>\n<B Margin="8"/>')}
        self.assertEqual(ct.new_literals(scan, ct.baseline_of(scan)), [])
        errors = ct.new_literals(scan, {"src/A.xaml": {'size · Margin="8"': 1}})
        self.assertEqual(len(errors), 1)
        self.assertIn("src/A.xaml:2", errors[0])


class Tokens(unittest.TestCase):
    def setUp(self):
        read = lambda name: (ct.TOKENS / name).read_text(encoding="utf-8")
        self.tokens = json.loads(read("tokens.json"))
        self.files = [read(n) for n in ("tokens.css", "Colors.Dark.xaml", "Colors.Light.xaml", "Metrics.xaml")]

    def test_xaml_durations_of_a_second_or_more_are_read(self):
        self.assertEqual(ct.xaml_millis("0:0:0.120"), 120)
        self.assertEqual(ct.xaml_millis("0:0:1"), 1000)
        self.assertEqual(ct.xaml_millis("0:1:0.5"), 60500)

    def test_a_stale_derivative_fails(self):
        self.tokens["color"]["dark"]["Bg"]["$value"] = "#123456"
        errors = ct.check_sync(self.tokens, *self.files)
        self.assertEqual(len(errors), 2, errors)

    def test_low_contrast_fails(self):
        self.tokens["color"]["light"]["Text"]["$value"] = "#EEEEEE"
        self.assertTrue(any("(light) · Text sobre Bg" in e for e in ct.check_contrast(self.tokens)))

    def test_a_known_exception_fails_when_worse_or_no_longer_needed(self):
        # The list is empty since E18o, so the mechanism is tried with an entry of its own.
        key = ("dark", "Danger", "DangerTint em SurfaceRaised")
        ct.KNOWN_CONTRAST[key] = 4.27
        self.addCleanup(ct.KNOWN_CONTRAST.pop, key)
        self.tokens["color"]["dark"]["Danger"]["$value"] = "#FF6B6B"
        self.assertEqual(ct.check_contrast(self.tokens), [])
        self.tokens["color"]["dark"]["Danger"]["$value"] = "#E05050"
        self.assertTrue(any("Danger sobre DangerTint em SurfaceRaised" in e for e in ct.check_contrast(self.tokens)))
        self.tokens["color"]["dark"]["Danger"]["$value"] = "#FFB0B0"
        self.assertTrue(any("exceção sem uso" in e for e in ct.check_contrast(self.tokens)))

    def test_contrast_of_black_on_white(self):
        self.assertAlmostEqual(ct.contrast(ct.rgba("#000000"), ct.rgba("#FFFFFF")), 21.0, places=1)

    def test_off_grid_spacing_and_radius_fail(self):
        self.tokens["space"]["1"]["$value"] = "5px"
        self.tokens["radius"]["Small"]["$value"] = "7px"
        self.assertEqual(len(ct.check_grid(self.tokens)), 2)


if __name__ == "__main__":
    unittest.main()
