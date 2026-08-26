import {
    Paper,
    Stack,
    Typography,
    Chip,
} from "@mui/material";

import type { AssessmentExecutionNode } from "../../../services/api/assessmentExecution";

export default function AssessmentFrameworkTree(
    {
        nodes,
        selectedNodeId,
        onSelect,
    }: {
        nodes: readonly AssessmentExecutionNode[];
        selectedNodeId: string | null;
        onSelect: (node: AssessmentExecutionNode) => void;
    },
) {
    return (
        <Stack spacing={1}>
            {nodes.map(
                node => (
                    <Paper
                        key={node.assessmentFrameworkNodeId}
                        variant="outlined"
                        onClick={() => onSelect(node)}
                        sx={{
                            p: 1.5,
                            cursor: "pointer",
                            borderColor:
                                node.assessmentFrameworkNodeId === selectedNodeId
                                    ? "primary.main"
                                    : "divider",
                        }}
                    >
                        <Typography
                            variant="body2"
                        >
                            {
                                node.code
                                    ? `${node.code} ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â ${node.title}`
                                    : node.title
                            }
                        </Typography>

                        {node.isAssessable && (
                            <Chip
                                size="small"
                                label={node.evaluationState}
                            />
                        )}
                    </Paper>
                ),
            )}
        </Stack>
    );
}
