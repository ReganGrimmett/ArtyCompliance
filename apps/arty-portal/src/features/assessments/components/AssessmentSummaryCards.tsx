import {
    Box,
    Chip,
    Stack,
    Typography,
} from "@mui/material";

import type { AssessmentSummary } from "../../../services/api/assessments";

export default function AssessmentSummaryCards(
    {
        assessments,
    }: {
        assessments: readonly AssessmentSummary[];
    },
) {
    const total =
        assessments.length;

    const finalized =
        assessments.filter(
            item =>
                item.isFinalized,
        ).length;

    const active =
        assessments.filter(
            item =>
                item.status === "In Progress",
        ).length;

    return (
        <Box
            sx={{
                display: "grid",
                gridTemplateColumns: {
                    xs: "1fr",
                    sm: "repeat(3, minmax(0, 1fr))",
                },
                gap: 2,
            }}
        >
            <Summary
                label="Total assessments"
                value={total}
            />

            <Summary
                label="Active"
                value={active}
            />

            <Summary
                label="Finalized"
                value={finalized}
            />
        </Box>
    );
}

function Summary(
    {
        label,
        value,
    }: {
        label: string;
        value: number;
    },
) {
    return (
        <Stack
            spacing={1}
            sx={{
                p: 2,
                border:
                    "1px solid",
                borderColor:
                    "divider",
                borderRadius: 2,
            }}
        >
            <Typography
                variant="body2"
                color="text.secondary"
            >
                {label}
            </Typography>

            <Chip
                label={value}
                sx={{
                    width: "fit-content",
                }}
            />
        </Stack>
    );
}
