const a=require('node:assert/strict'),p=require('../wwwroot/playtest/progression/policy.js');
const clear={rating:5,activeMilliseconds:50000,cells:Array(36),events:[],memberships:[{progression:{role:'steady'}}]};
a.equal(p.choose([]).size,6);
a.equal(p.choose([{...clear,events:[{type:'superUndo'}]}]).role,'steady');
a.equal(p.choose([{...clear,events:Array(3).fill({type:'superUndo'})}]).role,'recovery');
a.equal(p.choose([{...clear,memberships:[{progression:{role:'challenge'}}]}]).role,'recovery');
let history=[];const sizes=new Set(),types=new Set();for(let i=0;i<40;i++){const d=p.choose(history);sizes.add(d.size);if(d.role==='challenge')types.add(d.types);history.push({...clear,cells:Array(d.size**2),memberships:[{progression:d}]});}
a.deepEqual([...sizes].sort(),[5,6,7]);a.deepEqual([...types].sort(),[6,7,8]);console.log('Passed size variety, challenge-type rotation, booster tolerance and recovery tests.');
