import ast
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parent.parent
BLENDER_DIR = ROOT / "BlenderScripts"


class TestBlenderScripts(unittest.TestCase):
    def test_all_blender_scripts_parse_cleanly(self):
        py_files = sorted(BLENDER_DIR.glob("*.py"))
        self.assertGreaterEqual(len(py_files), 6)
        for path in py_files:
            source = path.read_text(encoding="utf-8")
            tree = ast.parse(source, filename=str(path))
            self.assertIsInstance(tree, ast.Module)

    def test_no_range_len_antipattern(self):
        for path in BLENDER_DIR.glob("*.py"):
            tree = ast.parse(path.read_text(encoding="utf-8"), filename=str(path))
            for node in ast.walk(tree):
                if isinstance(node, ast.Call) and isinstance(node.func, ast.Name) and node.func.id == "range":
                    for arg in node.args:
                        is_len_call = isinstance(arg, ast.Call) and isinstance(arg.func, ast.Name) and arg.func.id == "len"
                        self.assertFalse(is_len_call, f"Found range(len(...)) in {path.name}")

    def test_hero_car_exposes_modular_builders(self):
        hero_path = BLENDER_DIR / "build_hero_car.py"
        tree = ast.parse(hero_path.read_text(encoding="utf-8"))
        fn_names = {n.name for n in tree.body if isinstance(n, ast.FunctionDef)}
        expected = {"add_chassis_loft", "add_canopy_loft", "add_front_and_rear_details", "add_sculpted_body", "build_wheel"}
        self.assertTrue(expected.issubset(fn_names))


if __name__ == "__main__":
    unittest.main()
