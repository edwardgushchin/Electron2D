const root = "/electron2d-user";
const readyPath = "/.electron2d-userfs-ready";

function trackChanges(node, schedule) {
  const nodeOperations = node.node_ops;
  node.node_ops = { ...nodeOperations };

  for (const operation of ["mknod", "symlink"]) {
    if (nodeOperations[operation]) {
      node.node_ops[operation] = (...args) => {
        const child = nodeOperations[operation](...args);
        trackChanges(child, schedule);
        schedule();
        return child;
      };
    }
  }

  for (const operation of ["setattr", "rename", "unlink", "rmdir"]) {
    if (nodeOperations[operation]) {
      node.node_ops[operation] = (...args) => {
        const result = nodeOperations[operation](...args);
        schedule();
        return result;
      };
    }
  }

  const streamOperations = node.stream_ops;
  node.stream_ops = { ...streamOperations };
  for (const operation of ["write", "allocate", "msync"]) {
    if (streamOperations[operation]) {
      node.stream_ops[operation] = (...args) => {
        const result = streamOperations[operation](...args);
        schedule();
        return result;
      };
    }
  }
}

export async function restoreUserFileSystem(runtime) {
  const { FS, IDBFS } = runtime.Module;
  if (!IDBFS) {
    return null;
  }

  let mount;
  let available = false;
  let dirty = false;
  let pending;

  function sync(populate) {
    return new Promise((resolve, reject) => {
      IDBFS.syncfs(mount, populate, error => {
        if (error) {
          reject(error);
        } else {
          resolve();
        }
      });
    });
  }

  async function persist() {
    try {
      while (dirty) {
        dirty = false;
        await sync(false);
      }
    } catch (error) {
      available = false;
      FS.unlink(readyPath);
      console.warn("Could not persist user://.", error);
      throw error;
    } finally {
      pending = undefined;
    }
  }

  function schedule() {
    if (!available) {
      return;
    }
    dirty = true;
    if (!pending) {
      // Batch synchronous filesystem changes and serialize browser transactions.
      pending = Promise.resolve().then(persist);
      pending.catch(() => {});
    }
  }

  try {
    FS.mkdirTree(root);
    const backend = {
      ...IDBFS,
      mount(configuration) {
        const node = IDBFS.mount(configuration);
        trackChanges(node, schedule);
        return node;
      },
    };
    mount = FS.mount(backend, {}, root).mount;
    await sync(true);
    FS.writeFile(readyPath, "");
    available = true;
    return async () => {
      if (!available) {
        throw new Error("Persistent user:// storage is unavailable.");
      }
      await pending;
    };
  } catch (error) {
    if (mount) {
      FS.unmount(root);
    }
    console.warn("Using temporary user:// storage.", error);
    return null;
  }
}
