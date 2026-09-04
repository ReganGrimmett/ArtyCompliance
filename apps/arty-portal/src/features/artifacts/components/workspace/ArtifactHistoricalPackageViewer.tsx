import type { HistoricalArtifactPackageView } from "../../models/artifactHistoricalPackageViewerModel";

interface Props {
    packageView: HistoricalArtifactPackageView;
}

export function ArtifactHistoricalPackageViewer({packageView}: Props) {
    return (
        <section>
            <header>
                <h2>Historical Assessment Copy</h2>
                <strong>READ ONLY</strong>
            </header>

            <p>
                Captured: {packageView.capturedAt}
            </p>

            <div>
                {packageView.artifacts.map(item => (
                    <article key={item.artifactVersionId}>
                        <h3>{item.artifactName}</h3>
                        <p>
                            Version: {item.versionLabel}
                        </p>
                        <p>
                            Artifact Version ID: {item.artifactVersionId}
                        </p>
                        <p>
                            Hash: {item.hash ?? "Unavailable"}
                        </p>
                    </article>
                ))}
            </div>
        </section>
    );
}

