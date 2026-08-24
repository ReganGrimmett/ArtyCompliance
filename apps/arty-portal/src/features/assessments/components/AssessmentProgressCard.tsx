import {
    Box,
    LinearProgress,
    Paper,
    Stack,
    Typography,
} from "@mui/material";

import type { AssessmentSummary } from "../../../services/api/assessments";

export default function AssessmentProgressCard(
    {
        assessment,
    }: {
        assessment: AssessmentSummary;
    },
) {
    return (
        <Paper
            variant="outlined"
            sx={{
                p: 2,
            }}
        >
            <Stack spacing={1}>
                <Typography
                    variant="subtitle2"
                    color="text.secondary"
                >
                    Progress
                </Typography>

                <Typography variant="h5">
                    {
                        assessment
                            .progressPercent
                            .toFixed(0)
                    }%
                </Typography>

                <Box>
                    <LinearProgress
                        variant="determinate"
                        value={
                            assessment
                                .progressPercent
                        }
                        sx={{
                            height: 8,
                            borderRadius: 4,
                        }}
                    />
                </Box>
            </Stack>
        </Paper>
    );
}
