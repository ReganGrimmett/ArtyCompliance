import AssessmentRequirementStatusChip from "./AssessmentRequirementStatusChip"

import {
  Box,
  ButtonBase,
  Collapse,
  Typography,
} from "@mui/material"


import {
  useState,
} from "react"

import type {
  AssessmentExecutionNode,
} from "../../../../services/api/assessmentExecution"


interface Props {
  node: AssessmentExecutionNode
  children: AssessmentExecutionNode[]
  selectedNodeKey?: string
  onSelect: (
    node: AssessmentExecutionNode,
  ) => void
}


export default function AssessmentRequirementTreeNode({
  node,
  children,
  selectedNodeKey,
  onSelect,
}: Props) {

  const [
    expanded,
    setExpanded,
  ] = useState(true)


  const hasChildren =
    children.length > 0


  return (
    <Box>

      <ButtonBase
        onClick={() => onSelect(node)}
        sx={{
          width: "100%",
          justifyContent: "flex-start",
          textAlign: "left",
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
            fontWeight:
              node.isAssessable
                ? 600
                : 400,
          }}
        >
          {node.code}
          {" "}
          {node.title}


      <AssessmentRequirementStatusChip
        status={node.evaluationState}
      />
        </Typography>

      </ButtonBase>


      {
        hasChildren
        ? (
          <Box
            sx={{
              ml: 2,
            }}
          >

            <ButtonBase
              onClick={() =>
                setExpanded(value => !value)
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


            <Collapse
              in={expanded}
            >

              {
                children.map(child => (
                  <Box
                    key={child.nodeKey}
                  >

                    <AssessmentRequirementTreeNode
                      node={child}
                      children={[]}
                      selectedNodeKey={selectedNodeKey}
                      onSelect={onSelect}
                    />

                  </Box>
                ))
              }

            </Collapse>

          </Box>
        )
        : null
      }

    </Box>
  )
}
