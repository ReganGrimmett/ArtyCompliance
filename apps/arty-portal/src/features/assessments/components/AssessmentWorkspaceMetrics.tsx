import {
    Box,
    Card,
    CardContent,
    LinearProgress,
    Typography,
} from "@mui/material";

import type { AssessmentExecutionWorkspace } from "../../../services/api/assessmentExecution";

export default function AssessmentWorkspaceMetrics(
    {
        execution,
    }: {
        execution: AssessmentExecutionWorkspace;
    },
) {
    return (
        <Box
            sx={{
                display: "grid",
                gridTemplateColumns: {
                    xs: "1fr",
                    lg: "repeat(4, minmax(0, 1fr))",
                },
                gap: 2,
            }}
        >
            <Metric
                label="Progress"
                value={`${execution.progressPercent.toFixed(0)}%`}
            >
                <LinearProgress
                    variant="determinate"
                    value={execution.progressPercent}
                    sx={{
                        mt: 1,
                        height: 8,
                        borderRadius: 4,
                    }}
                />
            </Metric>

            <Metric
                label="Readiness"
                value={
                    execution.readinessPercent === null
                        ? "N/A"
                        : `${execution.readinessPercent.toFixed(0)}%`
                }
            />

            <Metric
                label="Score"
                value={
                    execution.currentScore ?? "N/A"
                }
            />

            <Metric
                label="Requirements"
                value={
                    execution.nodes.filter(
                        node =>
                            node.canonicalType === "Requirement",
                    ).length
                }
            />
        </Box>
    );
}

function Metric(
    {
        label,
        value,
        children,
    }: {
        label: string;
        value: string | number;
        children?: React.ReactNode;
    },
) {
    return (
        <Card>
            <CardContent>
                <Typography
                    variant="body2"
                    color="text.secondary"
                >
                    {label}
                </Typography>

                <Typography
                    variant="h4"
                    sx={{
                        mt: 1,
                    }}
                >
                    {value}
                </Typography>

                {children}
            </CardContent>
        </Card>
    );
}
