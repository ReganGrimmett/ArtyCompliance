import {
    Chip,
    Stack,
    Typography,
    Box,
} from "@mui/material";

import type { AssessmentDetail } from "../../../services/api/assessments";

export default function AssessmentWorkspaceHeader(
    {
        assessment,
    }: {
        assessment: AssessmentDetail;
        onBack: () => void;
    },
) {
    return (
        <Stack
            direction={{
                xs: "column",
                md: "row",
            }}
            spacing={2}
            sx={{
                justifyContent: "space-between",
            }}
        >
            <Box>
                <Typography
                    variant="h4"
                >
                    {assessment.name}
                </Typography>

                <Stack
                    direction="row"
                    spacing={1}
                    sx={{
                        mt: 1,
                        flexWrap: "wrap",
                    }}
                >
                    <Chip
                        size="small"
                        label={assessment.framework}
                    />

                    <Chip
                        size="small"
                        variant="outlined"
                        label={`Level ${assessment.level}`}
                    />

                    <Chip
                        size="small"
                        variant="outlined"
                        label={assessment.status}
                    />

                    {assessment.isFinalized && (
                        <Chip
                            size="small"
                            color="success"
                            label="Finalized"
                        />
                    )}
                </Stack>
            </Box>
        </Stack>
    );
}
