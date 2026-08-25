export type FrameworkHierarchyType =
 | "Framework"
 | "Domain"
 | "Control"
 | "Objective"
 | "Requirement"


export interface FrameworkHierarchyNode {

 id:string

 name:string

 type:FrameworkHierarchyType

 children:FrameworkHierarchyNode[]

}


export function hasFrameworkChildren(
 node:FrameworkHierarchyNode
){

 return node.children.length > 0

}
