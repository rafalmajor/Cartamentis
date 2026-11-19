# ADR-002: Implementing WPF Features for Node Management and Domain Operations

## Status
✅ Accepted

## Context
The **Cartamentis** application requires enhancements to its WPF interface to support:
- **Editing node names** (Topics) in an intuitive and efficient manner.
- **Domain operations** such as moving nodes, adding children, and deleting nodes.
- **Undo/Redo functionality** to allow users to revert or reapply changes.

These features are critical for improving user experience and ensuring the application meets the functional requirements of a mind-mapping tool.

## Decision
We will implement the following solutions:

### **1. Editing Node Names**
- **Double-Click**: Users can double-click on a node to edit its name.
- **Keyboard Shortcut (F2)**: Users can press F2 to edit the name of the selected node.

### **2. Domain Operations**
- **Drag & Drop**: Users can drag and drop nodes to reorganize the hierarchy.
- **Side Panel**: A side panel will provide access to additional operations (e.g., add child, delete, rename).

### **3. Undo/Redo**
- **Command Pattern**: Implement the Command Pattern to enable undo/redo functionality for all operations.

## Alternatives Considered

### **Editing Node Names**
- **Context Menu**: Right-click to edit node names.
  - **Pros**: More controlled environment for validation.
  - **Cons**: Requires more clicks, less intuitive.

- **Toolbar Button**: A dedicated button to edit node names.
  - **Pros**: Easy to discover.
  - **Cons**: Takes up screen space, less efficient.

### **Domain Operations**
- **Toolbar Menu**: A toolbar with buttons for domain operations.
  - **Pros**: Quick access to operations.
  - **Cons**: Less flexible, takes up screen space.

- **Keyboard Shortcuts**: Use keyboard shortcuts for domain operations.
  - **Pros**: Fast for advanced users.
  - **Cons**: Less intuitive for beginners.

### **Undo/Redo**
- **Simple History**: Store the state of the `MindMap` before each operation.
  - **Pros**: Simple to implement.
  - **Cons**: Inefficient for large maps, limited scalability.

## Consequences

### **Positive**
- **Improved User Experience**: Intuitive and efficient interactions for managing nodes.
- **Scalability**: Command Pattern allows for easy addition of new operations.
- **Flexibility**: Combination of Drag & Drop and Side Panel provides both intuitive and advanced functionality.

### **Negative**
- **Complexity**: Drag & Drop and Command Pattern require more complex implementation.
- **Testing**: Additional effort required to test interactions and undo/redo functionality.

## Related
- [ADR-001: Domain Model Design Decisions](ADR-001-Domain-Model-Design.md)