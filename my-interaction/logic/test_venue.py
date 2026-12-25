import unittest
from display import DEFAULT,assign,validate
A=[0,0,1920,1080]
W=[-8192,0,8192,2160]
F=[1920,0,2944,1408]
class Displays(unittest.TestCase):
    def test_primary_only(self):
        self.assertEqual(assign([W],DEFAULT),dict(admin=1))
    def test_negative_coordinates_swapped(self):
        self.assertEqual(assign([A,W,F],DEFAULT),dict(wall=2,floor=3,admin=1))
    def test_approx(self):
        self.assertEqual(assign([A,[0,0,4096,1080],[0,0,2048,1024]],DEFAULT),dict(wall=2,floor=3,admin=1))
    def test_override(self):
        self.assertEqual(assign([A,W,[0,0,3840,2160]],validate({'floorSize':[3840,2160]})),dict(wall=2,floor=3,admin=1))
    def test_no_spare(self):
        self.assertEqual(assign([W,F],DEFAULT),dict(wall=1,floor=2))
    def test_manual(self):
        self.assertEqual(assign([A,F,W],validate({'auto':False,'floor':3,'wall':2})),dict(admin=1,floor=3,wall=2))
    def test_clash(self):
        self.assertEqual(assign([A,F,W],validate({'auto':False,'admin':2})),dict(floor=2,wall=3))
    def test_reject_config(self):
        with self.assertRaises(ValueError):validate({'floorSize':[0,3]})
