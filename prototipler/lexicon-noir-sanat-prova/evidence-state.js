export const EVIDENCE_IDS=['clueNote','clueCloth','clueFootprint'];
export function createEvidenceState(raw){
 let saved;try{saved=JSON.parse(raw);}catch{saved=null;}
 const collected=new Set(saved?.version===1&&Array.isArray(saved.collected)?saved.collected.filter(id=>EVIDENCE_IDS.includes(id)):[]);
 return{has:id=>collected.has(id),ids:()=>[...collected],collect(id){if(!EVIDENCE_IDS.includes(id)||collected.has(id))return false;collected.add(id);return true;},reset(){collected.clear();},serialize:()=>JSON.stringify({version:1,collected:[...collected]})};
}
