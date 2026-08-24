import {
  Box,
  ButtonBase,
  Collapse,
  Typography,
} from "@mui/material"

import {
  useEffect,
  useState,
} from "react"

import type {
  AssessmentExecutionNode,
} from "../../../../services/api/assessmentExecution"

import AssessmentRequirementStatusChip from "./AssessmentRequirementStatusChip"


interface Props {
  node: AssessmentExecutionNode
  children: AssessmentExecutionNode[]
  selectedNodeKey?: string
  expandedAll: boolean
  onSelect: (
    node: AssessmentExecutionNode,
  ) => void
}


export default function AssessmentRequirementTreeNode({
  node,
  children,
  selectedNodeKey,
  expandedAll,
  onSelect,
}: Props) {

  const [
    expanded,
    setExpanded,
  ] = useState(expandedAll)


  useEffect(() => {
    setExpanded(expandedAll)
  }, [
    expandedAll,
  ])


  return (
    <Box>

      <ButtonBase
        onClick={() => onSelect(node)}
        sx={{
          width: "100%",
          justifyContent: "flex-start",
          p: 1,
          borderRadius: 1,
          backgroundColor:
            selectedNodeKey === node.nodeKey
              ? "action.selected"
              : undefined,
        }}
      >

        <Typography
          variant="body2"
          sx={{
            fontWeight: node.isAssessable ? 700 : 500,
          }}
        >
          {node.code} {node.title}

          {" "}

          <AssessmentRequirementStatusChip
            status={node.evaluationState}
          />

        </Typography>

      </ButtonBase>


      {
        children.length > 0 &&
        <>

          <ButtonBase
            onClick={() =>
              setExpanded(
                value => !value,
              )
            }
          >

            <Typography
              variant="caption"
              color="text.secondary"
            >
              {
                expanded
                  ? "Collapse"
                  : "Expand"
              }
            </Typography>

          </ButtonBase>


          <Collapse in={expanded}>

            <Box sx={{ ml: 2 }}>

              {
                children.map(child => (

                  <AssessmentRequirementTreeNode
                    key={child.nodeKey}
                    node={child}
                    children={[]}
                    selectedNodeKey={selectedNodeKey}
                    expandedAll={expandedAll}
                    onSelect={onSelect}
                  />

                ))
              }

            </Box>

          </Collapse>

        </>
      }

    </Box>
  )
}
