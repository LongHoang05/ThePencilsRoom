/**
 * Undo/Redo command stack for transform, spawn, delete, and property edits.
 */
export class EditorHistory {
    constructor(maxSize = 60, onChange = null) {
        this.undoStack = [];
        this.redoStack = [];
        this.maxSize = maxSize;
        this.onChange = onChange;
    }

    push(command) {
        this.undoStack.push(command);
        if (this.undoStack.length > this.maxSize) {
            this.undoStack.shift();
        }
        this.redoStack.length = 0;
        this.onChange?.();
    }

    canUndo() {
        return this.undoStack.length > 0;
    }

    canRedo() {
        return this.redoStack.length > 0;
    }

    undo() {
        const cmd = this.undoStack.pop();
        if (!cmd) return;
        cmd.undo();
        this.redoStack.push(cmd);
        this.onChange?.();
    }

    redo() {
        const cmd = this.redoStack.pop();
        if (!cmd) return;
        cmd.redo();
        this.undoStack.push(cmd);
        this.onChange?.();
    }

    clear() {
        this.undoStack.length = 0;
        this.redoStack.length = 0;
        this.onChange?.();
    }
}
