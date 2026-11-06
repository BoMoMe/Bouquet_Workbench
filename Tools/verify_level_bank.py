"""Audit the delivered seven-configuration prebuilt bank without generating boards."""
import generate_level_bank as g

def main():
 g.OUT=g.ROOT/'Data/LevelBanks/progression-v2'
 manifest=g.read(g.OUT/'manifest.json')
 g.FAMILIES=[(f['folder'],f['size'],f['intendedRole'],f['chainStage'],f['typeRange'][0]) for f in manifest['families']]
 assert len(g.FAMILIES)==7 and manifest['targetTotal']==7000
 for f in manifest['families']:
  index=g.read(g.OUT/f['folder']/'index.json');assert index['count']==1000
  for entry in index['entries']:
   b=g.read(g.OUT/f['folder']/entry['file'])
   assert b['size']==f['size'] and b['tags']['intendedRole']==f['intendedRole']
   assert f['typeRange'][0]<=b['localTypeCount']<=f['typeRange'][1]
   assert len(set(b['cells']))==b['localTypeCount']
 total=g.verify();assert total==7000
 print('All seven configuration counts, role/type tags, certificates, hints and duplicate checks passed.')
if __name__=='__main__':main()
