const families = [
  ['relief',5,6], ['steady',5,5], ['relief',6,8], ['steady',6,6],
  ['challenge',6,6], ['challenge',6,7], ['challenge',6,8], ['steady',7,8], ['challenge',7,8],
];
const fallbacks = { relief:['steady'], steady:['relief'], challenge:['steady','relief'] };

export function interval(seed) {
  return 3 + ((Math.imul(seed,1664525) + 1013904223) >>> 0) % 4;
}
export function burden(item) {
  return item.seconds / (({5:50,6:100,7:210}[item.width] ?? 50) * Math.max(.6,item.referenceCuts / 12)) +
    item.undos * .06 + item.resets * .4 + item.rewinds * .35 + item.hints * .1 + item.stall / 30 * .3;
}
// Unity PrebuiltProgressionPolicy revision 1, with generated families replacing catalogue entries.
export function choose(state,node,seed) {
  const fresh = state.recent.slice(-8).filter(item => item.fresh);
  let role = 'steady';
  if (state.recovery > 0 && state.consecutiveRelief < 2) role = 'relief';
  else if (fresh.length >= 2 && state.since >= 3 && burden(fresh.at(-1)) <= 1.6) {
    const average = fresh.reduce((sum,item) => sum + burden(item),0) / fresh.length;
    if (average <= 1.6 && state.since >= (average <= 1.2 ? 3 : state.challengeAt)) role = 'challenge';
  }
  let maximum = node < 40 ? 6 : 7;
  if (node <= 8) { role = 'relief'; maximum = 5; }
  else if (node <= 14) { if (role !== 'relief') role = 'steady'; maximum = 5; }
  else if (node < 25 && role === 'challenge') role = 'steady';

  const avoided = new Set(state.recent.slice(-3).map(item => item.family));
  const ordered = [role,...fallbacks[role]].flatMap(wanted => {
    const candidates = families.filter(([r,width]) => r === wanted && width <= maximum &&
      (role !== 'relief' || width !== 7)).map(([role,width,types]) =>
        ({role,width,types,family:role+'-'+width+'-'+types}));
    const offset = (seed >>> 0) % (candidates.length || 1);
    return [...candidates.slice(offset),...candidates.slice(0,offset)]
      .sort((a,b) => Number(avoided.has(a.family))-Number(avoided.has(b.family)));
  });
  if (role === 'relief' || node < 15 || (node - 15) % 5 !== 0) return ordered;
  const element = ['trellis', 'bud', 'glass', 'rainbow', 'lateral'][Math.floor((node - 15) / 5) % 5];
  const featured = ordered.filter(candidate => candidate.role === role && candidate.width >= 6)
    .map(candidate => ({ ...candidate, element, family:candidate.family + '-' + element }));
  return [...featured, ...ordered];

}
export function record(state,item,role,node) {
  state.recent = [...state.recent,item].slice(-8);
  if (!role) return;
  if (role === 'challenge') { state.since=0; state.challengeAt=interval(node); }
  else state.since++;
  if (role === 'relief') {
    state.consecutiveRelief++;
    state.recovery=Math.max(0,state.recovery-1);
  } else {
    state.consecutiveRelief=0;
    if (burden(item)>=2.8) state.recovery=2;
  }
}
