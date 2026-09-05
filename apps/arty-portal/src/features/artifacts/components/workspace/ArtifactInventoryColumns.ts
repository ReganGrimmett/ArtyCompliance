import type {
 ArtifactInventorySortField,
} from "./ArtifactInventoryFilterModel"


export type ArtifactInventoryColumn = {

 id:string

 label:string

 sortable:boolean

 sortField?:
  ArtifactInventorySortField

}


export const artifactInventoryColumns:
ArtifactInventoryColumn[] = [

 {
  id:"name",
  label:"Artifact Name",
  sortable:true,
  sortField:"name",
 },

 {
  id:"artifactType",
  label:"Type",
  sortable:true,
  sortField:"artifactType",
 },

 {
  id:"framework",
  label:"Framework",
  sortable:true,
  sortField:"framework",
 },

 {
  id:"objectiveMappingCount",
  label:"Objectives Mapped",
  sortable:true,
  sortField:"objectiveMappingCount",
 },

 {
  id:"assessmentUseCount",
  label:"Assessments Using",
  sortable:true,
  sortField:"assessmentUseCount",
 },

 {
  id:"collectionMethod",
  label:"Collection Type",
  sortable:true,
  sortField:"collectionMethod",
 },

 {
  id:"lastUpdated",
  label:"Last Updated",
  sortable:true,
  sortField:"lastUpdated",
 },

 {
  id:"status",
  label:"Status",
  sortable:true,
  sortField:"status",
 },

]