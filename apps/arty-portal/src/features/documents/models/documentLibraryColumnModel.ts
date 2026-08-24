export interface DocumentColumnPreference {

  key:string

  label:string

  visible:boolean

  order:number

}


export const defaultDocumentColumns:
DocumentColumnPreference[] = [

 {
  key:"name",
  label:"Document",
  visible:true,
  order:1,
 },

 {
  key:"status",
  label:"Status",
  visible:true,
  order:2,
 },

 {
  key:"owner",
  label:"Owner",
  visible:true,
  order:3,
 },

 {
  key:"version",
  label:"Version",
  visible:true,
  order:4,
 },

 {
  key:"modified",
  label:"Modified",
  visible:true,
  order:5,
 },

]
