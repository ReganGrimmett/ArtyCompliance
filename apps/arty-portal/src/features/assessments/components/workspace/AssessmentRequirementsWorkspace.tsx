import {
  Stack,
} from "@mui/material"

import {
  useMemo,
  useState,
} from "react"

import type {
  AssessmentExecutionNode,
  AssessmentExecutionWorkspace,
} from "../../../../services/api/assessmentExecution"

import AssessmentRequirementDetailPanel from "./AssessmentRequirementDetailPanel"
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

  const [
    selectedNode,
    setSelectedNode,
  ] = useState<AssessmentExecutionNode | null>(null)

  const [
    expanded,
    setExpanded,
  ] = useState(true)


  const childrenMap =
    useMemo(() => {

      const map =
        new Map<string, AssessmentExecutionNode[]>()

      execution.nodes.forEach(node => {

        const parent =
          node.parentAssessmentNodeId

        if (!parent) {
          return
        }

        const existing =
          map.get(parent) ?? []

        map.set(
          parent,
          [
            ...existing,
            node,
          ],
        )

      })

      return map

    }, [
      execution.nodes,
    ])


  const rootNodes =
    useMemo(
      () =>
        execution.nodes.filter(
          node =>
            !node.parentAssessmentNodeId &&
            (
              !search ||
              node.title
                .toLowerCase()
                .includes(
                  search.toLowerCase(),
                ) ||
              node.code
                .toLowerCase()
                .includes(
                  search.toLowerCase(),
                )
            ),
        ),
      [
        execution.nodes,
        search,
      ],
    )


  return (
    <Stack spacing={2}>

      <AssessmentRequirementToolbar
        search={search}
        onSearchChange={setSearch}
        onExpandAll={() => setExpanded(true)}
        onCollapseAll={() => setExpanded(false)}
      />


      {
        rootNodes.map(node => (

          <AssessmentRequirementTreeNode
            key={node.nodeKey}
            node={node}
            children={
              childrenMap.get(node.assessmentFrameworkNodeId) ?? []
            }
            selectedNodeKey={
              selectedNode?.nodeKey
            }
            expandedAll={expanded}
            onSelect={
              setSelectedNode
            }
          />

        ))
      }


      <AssessmentRequirementDetailPanel
        node={selectedNode}
      />

    </Stack>
  )
}
