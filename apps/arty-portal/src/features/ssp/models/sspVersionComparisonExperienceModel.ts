export interface SSPVersionComparison {

oldVersion:string

newVersion:string

changes:number

}


export function hasChanges(
comparison:SSPVersionComparison
){

return comparison.changes > 0

}
