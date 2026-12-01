(function(root){
function choose(trials){
 const done=trials.filter(t=>t.rating||t.skipped),last=done.at(-1),recent=done.slice(-3);
 const count=(t,type)=>(t?.events||[]).filter(e=>e.type===type).length;
 const heavy=t=>!!t&&(t.skipped||count(t,'superUndo')>=3||count(t,'reset')>=2||t.activeMilliseconds>240000*((t.cells?.length||36)/36));
 const previous=last?.memberships?.[0]?.progression,postRecovery=previous?.role==='recovery';
 const challenges=done.filter(t=>t.memberships?.[0]?.progression?.role==='challenge');
 const lastChallenge=done.map(t=>t.memberships?.[0]?.progression?.role).lastIndexOf('challenge');
 const sinceChallenge=lastChallenge<0?done.length:done.length-1-lastChallenge;
 let role='steady',size=6,types=6,chainStage=2,reason='Varied baseline';
 if(!done.length){role='recovery';size=6;types=8;reason='Comfortable six-by-six introduction';}
 else if(!postRecovery&&(heavy(last)||recent.filter(heavy).length>=2||previous?.role==='challenge')){role='recovery';size=5;types=6;reason='One relief board after substantial struggle or a challenge';}
 else if(done.length>=3&&sinceChallenge>=3){role='challenge';const index=challenges.length;types=[8,7,6][index%3];size=index%4===3?7:6;if(size===7)types=8;chainStage=3;reason='Rotating 2B challenge with six, seven or eight types';}
 else{const steadyCount=done.filter(t=>t.memberships?.[0]?.progression?.role==='steady').length;size=[6,5,6,7][steadyCount%4];types=size===7?8:6;}
 return{version:'trial-progression-v2',role,size,types,chainStage,completed:done.length,challengeIndex:challenges.length,reason,boosterUseAloneIsNotFailure:true};
}
root.ProgressionPolicy={choose};if(typeof module!=='undefined')module.exports=root.ProgressionPolicy;
})(typeof window==='undefined'?globalThis:window);
