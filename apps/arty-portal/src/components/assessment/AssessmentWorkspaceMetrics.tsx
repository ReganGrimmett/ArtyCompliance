import {
    Grid
} from "@mui/material";

import { MetricCard } from "../ui/MetricCard";

interface Props {
    progress: number;
    evidence: number;
    missingEvidence: number;
    findings: number;
    tasks: number;
}

export function AssessmentWorkspaceMetrics({
    progress,
    evidence,
    missingEvidence,
    findings,
    tasks
}: Props) {

    return (
        <Grid container spacing={2}>
            <Grid size={{ xs: 12, md: 4 }}>
                <MetricCard
                    label="Progress"
                    value={`${progress}%`}
                />
            </Grid>

            <Grid size={{ xs: 12, md: 4 }}>
                <MetricCard
                    label="Evidence"
                    value={evidence}
                />
            </Grid>

            <Grid size={{ xs: 12, md: 4 }}>
                <MetricCard
                    label="Missing Evidence"
                    value={missingEvidence}
                />
            </Grid>

            <Grid size={{ xs: 12, md: 4 }}>
                <MetricCard
                    label="Open Findings"
                    value={findings}
                />
            </Grid>

            <Grid size={{ xs: 12, md: 4 }}>
                <MetricCard
                    label="Open Tasks"
                    value={tasks}
                />
            </Grid>
        </Grid>
    );
}
