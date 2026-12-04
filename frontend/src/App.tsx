import { AddRecordForm } from "./records/AddRecordForm";
import { createCollection } from "./records/collection";

export function App() {
  const collection = createCollection();

  return (
    <main>
      <h1>Vinyl Tracker</h1>
      <AddRecordForm onAdd={collection.addRecord} />
    </main>
  );
}
