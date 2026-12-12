import importlib.util
import json
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest


spec = importlib.util.spec_from_file_location("trace", Path(__file__).with_name("check-eob-live-trace.py"))
trace = importlib.util.module_from_spec(spec)
spec.loader.exec_module(trace)


class LiveTraceTest(unittest.TestCase):
    def setUp(self):
        folder = TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.log = Path(folder.name) / "trace.csv"
        self.checkpoints = Path(folder.name) / "expected.json"
        self.checkpoints.write_text(json.dumps([
            {"label": "B newer", "level": 1, "block": 10, "facing": 2, "tiles": [10, 11], "library": [1, 2]},
            {"label": "A older", "level": 1, "block": 10, "facing": 2, "tiles": [10], "library": [1]},
            {"label": "B restored", "level": 1, "block": 10, "facing": 2, "tiles": [10, 11], "library": [1, 2]},
        ]))
        self.older = "1,10,2,1,10,library=1\n"
        self.newer = "1,10,2,2,10;11,floor=11:None,library=1;2\n"

    def test_round_trip(self):
        self.log.write_text("offline\n" + self.newer + self.older + self.newer + "finished\n")
        self.assertEqual(trace.verify(self.log, self.checkpoints),
                         [("B newer", 2), ("A older", 3), ("B restored", 4)])

    def test_stale_map_is_rejected(self):
        self.log.write_text(self.newer + self.older.replace("library=1", "library=1;2") + self.newer)
        with self.assertRaisesRegex(ValueError, "A older"):
            trace.verify(self.log, self.checkpoints)

    def test_wrong_order_is_rejected(self):
        self.log.write_text(self.older + self.newer + self.newer)
        with self.assertRaisesRegex(ValueError, "A older"):
            trace.verify(self.log, self.checkpoints)

    def test_bad_mask_is_rejected(self):
        self.log.write_text(self.newer + self.older + self.newer.replace(",2,2,", ",2,3,"))
        with self.assertRaisesRegex(ValueError, "inconsistent exploration"):
            trace.verify(self.log, self.checkpoints)


if __name__ == "__main__":
    unittest.main()
