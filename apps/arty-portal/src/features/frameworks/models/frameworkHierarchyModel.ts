export type FrameworkNodeType =
"Framework"
|
"Domain"
|
"Control"
|
"Requirement"
|
"Objective"


export interface FrameworkHierarchyNode {

id:string

frameworkId:string

type:FrameworkNodeType

parentId?:string

name:string

}


export function isRootFrameworkNode(
node:FrameworkHierarchyNode
){

return (
node.type==="Framework" &&
!node.parentId
)

}
