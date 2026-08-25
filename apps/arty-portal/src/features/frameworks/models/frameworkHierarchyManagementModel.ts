export type FrameworkNodeType =
 | "Framework"
 | "Domain"
 | "Control"
 | "Objective"
 | "Requirement"


export interface FrameworkNode {

 id:string

 name:string

 type:FrameworkNodeType

 children:FrameworkNode[]

}


export function hasChildren(
 node:FrameworkNode
){

 return node.children.length > 0

}
