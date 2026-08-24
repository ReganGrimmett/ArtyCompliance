import {
  useDocumentWorkspace,
} from "./DocumentWorkspaceContext"

import DocumentWorkspaceOverview from "./DocumentWorkspaceOverview"

import DocumentEditorPanel from "./DocumentEditorPanel"

import DocumentRelationshipsPanel from "./DocumentRelationshipsPanel"

import DocumentVersionHistoryPanel from "./DocumentVersionHistoryPanel"

import DocumentActivityPanel from "./DocumentActivityPanel"

import DocumentGovernancePanel from "./DocumentGovernancePanel"


export default function DocumentWorkspaceContent(){

 const {
  section,
 } =
 useDocumentWorkspace()


 switch(section){

  case "editor":
    return <DocumentEditorPanel
      value=""
      onChange={()=>{}}
    />


  case "relationships":
    return <DocumentRelationshipsPanel />


  case "versions":
    return <DocumentVersionHistoryPanel />


  case "activity":
    return <DocumentActivityPanel />


  case "approvals":
    return <DocumentGovernancePanel />


  default:
    return <DocumentWorkspaceOverview />

 }

}
