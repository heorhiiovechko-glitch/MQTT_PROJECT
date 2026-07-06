// IndexedDB-backed storage for the user's uploaded background video.
// Stored as a Blob under a single key — large enough to survive across reloads,
// not big enough to bother with chunking.

const DB_NAME = "windflow-bg-video";
const STORE = "videos";
const KEY = "intro";
const VERSION = 1;

function openDB(): Promise<IDBDatabase> {
  return new Promise((resolve, reject) => {
    if (typeof indexedDB === "undefined") {
      reject(new Error("IndexedDB not available"));
      return;
    }
    const req = indexedDB.open(DB_NAME, VERSION);
    req.onupgradeneeded = () => {
      req.result.createObjectStore(STORE);
    };
    req.onsuccess = () => resolve(req.result);
    req.onerror = () => reject(req.error);
  });
}

function awaitRequest<T>(req: IDBRequest<T>): Promise<T> {
  return new Promise((resolve, reject) => {
    req.onsuccess = () => resolve(req.result);
    req.onerror = () => reject(req.error);
  });
}

export async function saveBackgroundVideo(file: File): Promise<void> {
  const db = await openDB();
  const tx = db.transaction(STORE, "readwrite");
  await awaitRequest(tx.objectStore(STORE).put(file, KEY));
}

export type VideoMeta = { name: string; size: number; type: string };

export async function getBackgroundVideoMeta(): Promise<VideoMeta | null> {
  try {
    const db = await openDB();
    const tx = db.transaction(STORE, "readonly");
    const value = await awaitRequest(tx.objectStore(STORE).get(KEY));
    if (!value) return null;
    const file = value as File | Blob;
    return {
      name: (file as File).name ?? "intro",
      size: file.size,
      type: file.type,
    };
  } catch {
    return null;
  }
}

export async function getBackgroundVideoUrl(): Promise<string | null> {
  try {
    const db = await openDB();
    const tx = db.transaction(STORE, "readonly");
    const blob = (await awaitRequest(tx.objectStore(STORE).get(KEY))) as Blob | undefined;
    if (!blob) return null;
    return URL.createObjectURL(blob);
  } catch {
    return null;
  }
}

export async function clearBackgroundVideo(): Promise<void> {
  const db = await openDB();
  const tx = db.transaction(STORE, "readwrite");
  await awaitRequest(tx.objectStore(STORE).delete(KEY));
}
