import {
  Stack,
} from "@mui/material"

import {
  useState,
} from "react"

import type {
  AssessmentExecutionWorkspace,
} from "../../../../services/api/assessmentExecution"

import AssessmentRequirementToolbar from "./AssessmentRequirementToolbar"

import AssessmentRequirementTreeNode from "./AssessmentRequirementTreeNode"


interface Props {
  execution: AssessmentExecutionWorkspace
}


export default function AssessmentRequirementsWorkspace({
  execution,
}: Props) {

  const [
    search,
    setSearch,
  ] = useState("")





  const filteredNodes =
    execution.nodes.filter(node =>
      node.title
        .toLowerCase()
        .includes(search.toLowerCase())
    )


  return (
    <Stack
      spacing={2}
    >

      <AssessmentRequirementToolbar
        search={search}
        onSearchChange={setSearch}
        onExpandAll={() => {}}
        onCollapseAll={() => {} }
      />


      {
        (filteredNodes ?? []).map(node => (
          <AssessmentRequirementTreeNode
            key={node.nodeKey}
            node={node}
            children={[]}
            onSelect={() => {}}
          />
        ))
      }


    </Stack>
  )
}
