const listeners = new Set<(credential: string) => void>();

export const observeSessionLoss = (listener: (credential: string) => void) => {
  listeners.add(listener);
  return () => {
    listeners.delete(listener);
  };
};

export const reportSessionLoss = (credential: string): void => {
  for (const listener of listeners) {
    listener(credential);
  }
};
