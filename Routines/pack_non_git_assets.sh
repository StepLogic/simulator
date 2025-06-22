#!/bin/bash

# Script with zip_folders function that takes folder list as argument
# Usage examples at the bottom of the script

# Function to zip up a list of folders
# Usage: zip_folders "output_name" folder1 folder2 folder3 ...
# Usage: zip_folders "auto" folder1 folder2 folder3 ... (for auto-timestamped name)
zip_folders() {
    # Check if at least 2 arguments are provided
    if [ $# -lt 2 ]; then
        echo "Error: zip_folders requires at least 2 arguments (output_name and folder)"
        echo "Usage: zip_folders \"output_name\" folder1 folder2 folder3 ..."
        echo "       zip_folders \"auto\" folder1 folder2 folder3 ... (auto-timestamped)"
        return 1
    fi
    
    # Get output filename (first argument)
    local OUTPUT_NAME="$1"
    shift  # Remove first argument, leaving only folder names
    
    # Handle auto-timestamped filename
    if [ "$OUTPUT_NAME" = "auto" ]; then
        OUTPUT_NAME="backup_$(date +%Y%m%d_%H%M%S).zip"
    fi
    
    # Add .zip extension if not present
    if [[ ! "$OUTPUT_NAME" =~ \.zip$ ]]; then
        OUTPUT_NAME="${OUTPUT_NAME}.zip"
    fi
    
    # Array to store valid folders
    local VALID_FOLDERS=()
    
    # Check if folders exist and collect valid ones
    echo "Checking folders..."
    for folder in "$@"; do
        if [ -d "$folder" ]; then
            VALID_FOLDERS+=("$folder")
            echo "✓ Found: $folder"
        else
            echo "✗ Warning: Folder '$folder' does not exist, skipping..."
        fi
    done
    
    # Check if we have any valid folders
    if [ ${#VALID_FOLDERS[@]} -eq 0 ]; then
        echo "Error: No valid folders found!"
        return 1
    fi
    
    # Create the zip file
    echo ""
    echo "Creating zip file: $OUTPUT_NAME"
    echo "Folders to include: ${VALID_FOLDERS[*]}"
    
    # Use zip command to create archive
    echo "Running: zip -r \"$OUTPUT_NAME\" ${VALID_FOLDERS[*]}"
    if zip -r "$OUTPUT_NAME" "${VALID_FOLDERS[@]}"; then
        echo ""
        echo "✓ Successfully created: $OUTPUT_NAME"
        
        # Show file size
        if command -v du >/dev/null 2>&1; then
            local SIZE=$(du -h "$OUTPUT_NAME" | cut -f1)
            echo "  File size: $SIZE"
        fi
        
        # Show contents
        echo "  Contents:"
        zip -sf "$OUTPUT_NAME" | head -10
        
        local TOTAL_FILES=$(zip -sf "$OUTPUT_NAME" | wc -l)
        if [ $TOTAL_FILES -gt 10 ]; then
            echo "  ... and $((TOTAL_FILES - 10)) more files"
        fi
        
        return 0
    else
        echo "✗ Error: Failed to create zip file"
        return 1
    fi
}


FOLDERS_TO_ZIP_ASSETS=(
"Assets/Animations" "Assets/Editor" "Assets/Effects" "Assets/GlobalSettings" "Assets/HDRPDefaultResources/" "Assets/Materials/" "Assets/Models/" "Assets/Prefabs/" "Assets/PreviewEnvironmentAssets/" "Assets/Scenes/" "Assets/Shaders/" "Assets/Tests/" "Assets/TextMesh Pro/" "Assets/UI/"
)
FOLDERS_TO_ZIP_AUXILLIARY=("AssetsBundle" "BaseAssets" "~Constants")

echo "=== Zipping Up Assets ==="
zip_folders "Assets" "${FOLDERS_TO_ZIP_ASSETS[@]}"

echo ""
echo "=== Zipping Up Auxilliary ==="
zip_folders "Auxilliary" "${FOLDERS_TO_ZIP_AUXILLIARY[@]}"

