import { Errored, Loading } from "solid-js";
import { AddRecordForm } from "./records/AddRecordForm";
import { createCollection } from "./records/collection";
import { RecordList } from "./records/RecordList";

const loadFailed = "Your collection could not be loaded. Please reload the page.";

export function App() {
  const collection = createCollection();

  return (
    <main>
      <h1>Vinyl Tracker</h1>
      <AddRecordForm onAdd={collection.addRecord} />
      <Errored
        fallback={(error) => (
          <p class="collection-error" role="alert">
            {error() instanceof Error ? (error() as Error).message : loadFailed}
          </p>
        )}
      >
        <Loading fallback={<p class="collection-loading">Loading collection…</p>}>
          <RecordList records={collection.records()} />
        </Loading>
      </Errored>
    </main>
  );
}
