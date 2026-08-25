export type FrameworkNodeType =
| "Framework"
| "Domain"
| "Control"
| "Objective"
| "Requirement"


export interface FrameworkHierarchyNode {

id:string

name:string

type:FrameworkNodeType

children:FrameworkHierarchyNode[]

}


export function hasChildren(
node:FrameworkHierarchyNode
){

return node.children.length > 0

}
