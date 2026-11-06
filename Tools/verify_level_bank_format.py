"""Focused bank-format regressions; full bank audit is --verify."""
import unittest
from generate_level_bank import canonical,enrich,request,FAMILIES
class BankTests(unittest.TestCase):
 def setUp(self):
  self.cells=[1+i//5 for i in range(25)]
  self.cuts=[{'start':i*5,'end':i*5+4} for i in range(5)]
 def payload(self):return {'cells':self.cells,'solution':self.cuts,'methodRevision':'fixture','searchLimited':False,'groupCount':5}
 def test_dihedral_and_type_normalization(self):
  cells=self.cells;n=5;rotated=[cells[(n-1-x)*n+y] for y in range(n) for x in range(n)]
  self.assertEqual(canonical(cells,n),canonical(rotated,n))
  self.assertEqual(canonical(cells,n),canonical([6-x for x in cells],n))
  changed=list(cells);changed[0]=2;self.assertNotEqual(canonical(cells,n),canonical(changed,n))
 def test_verified_solution_and_hint_suffixes(self):
  b=enrich(self.payload(),FAMILIES[1],request(1,5,2,5),'fixture-source')
  self.assertFalse(b['certificate']['isMinimumProven']);self.assertEqual(len(b['hintSupport']['states']),5)
  mask=(1<<25)-1
  for h in b['hintSupport']['states']:
   self.assertEqual(int(h['stateMaskHex'],16),mask)
   for i in h['removedCells']:mask &= ~(1<<i)
   self.assertEqual(int(h['nextStateMaskHex'],16),mask)
  self.assertEqual(mask,0);self.assertEqual(b['tags']['roleStatus'],'provisional-configuration-tag-not-human-calibrated')
 def test_bad_certificate_rejected(self):
  b=self.payload();b['solution']=b['solution'][:-1]
  with self.assertRaises(ValueError):enrich(b,FAMILIES[1],request(1,5,2,5),'fixture-source')
if __name__=='__main__':unittest.main()
