import { For, Show } from "solid-js";
import type { RecordResponse } from "../api/types";

export interface RecordListProps {
  /** The collection, already in display order (newest first). */
  records: RecordResponse[];
}

/** The collection as a table (US2); absent values are shown as empty cells. */
export function RecordList(props: RecordListProps) {
  return (
    <section class="collection" aria-labelledby="collection-heading">
      <h2 id="collection-heading">Your collection</h2>
      <Show
        when={props.records.length > 0}
        fallback={
          <p class="empty-state">
            Your collection is empty. Add your first record with the form above.
          </p>
        }
      >
        <div class="table-scroll">
          <table>
            <thead>
              <tr>
                <th scope="col">Artist</th>
                <th scope="col">Title</th>
                <th scope="col">Year</th>
                <th scope="col">Format</th>
                <th scope="col">Country</th>
                <th scope="col">Catalog number</th>
                <th scope="col">Note</th>
              </tr>
            </thead>
            <tbody>
              <For each={props.records} keyed={(record) => record.id}>
                {(record) => (
                  <tr>
                    <td>{record().artist}</td>
                    <td>{record().title}</td>
                    <td>{record().year ?? ""}</td>
                    <td>{record().format ?? ""}</td>
                    <td>{record().country ?? ""}</td>
                    <td>{record().catalogNumber ?? ""}</td>
                    <td class="record-note">{record().note ?? ""}</td>
                  </tr>
                )}
              </For>
            </tbody>
          </table>
        </div>
      </Show>
    </section>
  );
}
