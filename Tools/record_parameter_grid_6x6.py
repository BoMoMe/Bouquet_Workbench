"""Record the requested 6x6 parameter grid; no bot evaluation."""
import itertools,json,time,urllib.request
from pathlib import Path
from bot_study import ROOT,write,load,digest
from bot_rules import Rules
OUT=ROOT/'Data/Studies/mg-6x6-parameter-grid'
def main():
    path=OUT/'manifest.json'
    manifest=load(path) if path.exists() else {'version':1,'size':6,'boardsPerSample':20,'diagonalInterpretation':'Both seedBias and chainOrientationBias; group count bias stays 0.5','samples':[]}
    for bias,types,minimum in itertools.product((.25,.75),(5,6,7,8),(3,4,5,6)):
        name=f'diag-{int(bias*100)}-types-{types}-min-{minimum}'
        sample=next((s for s in manifest['samples'] if s['name']==name),None)
        if sample is None:
            sample={'name':name,'diagonalBias':bias,'flowerTypes':types,'minimumGroups':minimum,'boards':[],'failures':[]};manifest['samples'].append(sample)
        for offset in range(200):
            if len(sample['boards'])>=20:break
            seed=20000+offset
            if any(x['seed']==seed for x in sample['boards']+sample['failures']):continue
            request={'method':'Manual','seed':seed,'node':1,'sameTypeCycle':True,'manual':{'seedBias':bias,'chainOrientationBias':bias,'chainGroupCountBias':.5,'minimumGroups':minimum,'minimumTypes':types,'maximumTypes':types},'tuning':{'boardSize':6,'constructionNodes':200000,'timeBudgetMilliseconds':60000}}
            with urllib.request.urlopen(urllib.request.Request('http://127.0.0.1:5187/api/generate',json.dumps(request).encode(),{'Content-Type':'application/json'}),timeout=180) as response:b=json.load(response)
            if not b.get('cells'):
                sample['failures'].append({'seed':seed,'response':b});write(path,manifest);continue
            assert Rules(b['cells'],6).verify(b['solution'])
            write(OUT/name/(b['id']+'.json'),b)
            sample['boards'].append({'id':b['id'],'seed':seed,'cellHash':digest(b['cells']),'actualTypes':len(set(b['cells'])-{0}),'groupCount':b.get('groupCount')})
            write(path,manifest)
        print(name, len(sample['boards']), 'recorded',len(sample['failures']),'rejected',flush=True)
    manifest['complete']=all(len(s['boards'])==20 for s in manifest['samples']);manifest['totalBoards']=sum(len(s['boards']) for s in manifest['samples']);write(path,manifest)
    print('COMPLETE',manifest['totalBoards'],flush=True)
if __name__=='__main__':main()
