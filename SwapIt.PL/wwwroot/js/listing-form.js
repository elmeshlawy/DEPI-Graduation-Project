document.addEventListener('DOMContentLoaded', function () {
    const typeRadios = document.querySelectorAll('input[name="ListingType"]');
    const priceSection = document.getElementById('priceSection');
    const swapSection = document.getElementById('swapSection');
    const acceptAnyCategoryCheck = document.getElementById('acceptAnyCategoryCheck');
    const specificCategoriesContainer = document.getElementById('specificCategoriesContainer');

    // 1. Dynamic Show/Hide for Listing Type (Sale / Swap / Both)
    function updateListingTypeFields() {
        const selectedRadio = document.querySelector('input[name="ListingType"]:checked');
        if (!selectedRadio) return;

        const val = selectedRadio.value; // "Sale", "Swap", or "Both" (or 1, 2, 3)

        if (val === 'Sale' || val === '1') {
            if (priceSection) priceSection.style.display = 'block';
            if (swapSection) swapSection.style.display = 'none';
        } else if (val === 'Swap' || val === '2') {
            if (priceSection) priceSection.style.display = 'none';
            if (swapSection) swapSection.style.display = 'block';
        } else { // "Both" or '3'
            if (priceSection) priceSection.style.display = 'block';
            if (swapSection) swapSection.style.display = 'block';
        }
    }

    typeRadios.forEach(function (radio) {
        radio.addEventListener('change', updateListingTypeFields);
    });
    updateListingTypeFields();

    // 2. Any Category Checkbox Toggle
    if (acceptAnyCategoryCheck && specificCategoriesContainer) {
        function updateCategoryCheckboxes() {
            if (acceptAnyCategoryCheck.checked) {
                specificCategoriesContainer.style.opacity = '0.5';
                specificCategoriesContainer.style.pointerEvents = 'none';
                specificCategoriesContainer.querySelectorAll('input[type="checkbox"]').forEach(c => c.checked = false);
            } else {
                specificCategoriesContainer.style.opacity = '1';
                specificCategoriesContainer.style.pointerEvents = 'auto';
            }
        }

        acceptAnyCategoryCheck.addEventListener('change', updateCategoryCheckboxes);
        updateCategoryCheckboxes();
    }

    // 3. Multi-Image Live Uploader with Client-Side Validation
    const imageInput = document.getElementById('listingImageInput');
    const dropZone = document.getElementById('imageDropZone');
    const previewContainer = document.getElementById('imagePreviewContainer');
    const uploadErrorAlert = document.getElementById('imageUploadError');

    const MAX_IMAGES = 6;
    const MAX_SIZE_BYTES = 5 * 1024 * 1024; // 5 MB
    const ALLOWED_TYPES = ['image/jpeg', 'image/png', 'image/webp'];

    // In-memory array of selected File objects
    const selectedFiles = [];

    function showError(msg) {
        if (uploadErrorAlert) {
            uploadErrorAlert.textContent = msg;
            uploadErrorAlert.classList.remove('d-none');
        }
    }

    function clearError() {
        if (uploadErrorAlert) {
            uploadErrorAlert.textContent = '';
            uploadErrorAlert.classList.add('d-none');
        }
    }

    function renderPreviews() {
        if (!previewContainer) return;

        // Existing image cards rendered on server are preserved in container
        const newPreviewCards = previewContainer.querySelectorAll('.preview-card-new');
        newPreviewCards.forEach(c => c.remove());

        const existingCount = previewContainer.querySelectorAll('.preview-card-existing').length;

        selectedFiles.forEach((file, index) => {
            const card = document.createElement('div');
            card.className = 'col-6 col-sm-4 col-md-3 preview-card-new';

            const cardInner = document.createElement('div');
            cardInner.className = 'card h-100 border rounded-3 overflow-hidden shadow-xs position-relative';

            const img = document.createElement('img');
            img.className = 'w-100 object-fit-cover';
            img.style.height = '140px';
            img.alt = file.name;

            const reader = new FileReader();
            reader.onload = function (e) {
                img.src = e.target.result;
            };
            reader.readAsDataURL(file);

            // Cover badge if this is the first image overall
            if (existingCount === 0 && index === 0) {
                const coverBadge = document.createElement('span');
                coverBadge.className = 'badge bg-teal position-absolute top-0 start-0 m-2 shadow-xs';
                coverBadge.style.backgroundColor = 'var(--primary-teal)';
                coverBadge.textContent = 'Cover Photo';
                cardInner.appendChild(coverBadge);
            }

            // Remove button
            const removeBtn = document.createElement('button');
            removeBtn.type = 'button';
            removeBtn.className = 'btn btn-danger btn-icon position-absolute top-0 end-0 m-2 shadow-sm';
            removeBtn.style.width = '28px';
            removeBtn.style.height = '28px';
            removeBtn.style.fontSize = '0.75rem';
            removeBtn.innerHTML = '<i class="bi bi-x"></i>';
            removeBtn.title = 'Remove photo';
            removeBtn.addEventListener('click', function () {
                selectedFiles.splice(index, 1);
                updateFileInput();
                renderPreviews();
            });

            cardInner.appendChild(img);
            cardInner.appendChild(removeBtn);
            card.appendChild(cardInner);
            previewContainer.appendChild(card);
        });

        // Update cover badge on existing cards if any
        const existingCoverBadge = previewContainer.querySelector('.preview-card-existing:first-child .badge-cover');
        if (existingCoverBadge) {
            existingCoverBadge.style.display = 'inline-block';
        }
    }

    function updateFileInput() {
        if (!imageInput) return;
        const dataTransfer = new DataTransfer();
        selectedFiles.forEach(f => dataTransfer.items.add(f));
        imageInput.files = dataTransfer.files;
    }

    function rejectSelection(message) {
        updateFileInput();
        showError(message);
    }

    function handleFiles(files) {
        clearError();
        if (dropZone) dropZone.classList.remove('border-danger');
        const existingCount = previewContainer ? previewContainer.querySelectorAll('.preview-card-existing').length : 0;
        const totalAfter = existingCount + selectedFiles.length + files.length;

        if (totalAfter > MAX_IMAGES) {
            rejectSelection(`You can upload a maximum of ${MAX_IMAGES} photos total. Selected: ${totalAfter}`);
            return;
        }

        for (let i = 0; i < files.length; i++) {
            const file = files[i];

            if (!ALLOWED_TYPES.includes(file.type)) {
                rejectSelection(`File "${file.name}" is not a supported format. Please upload JPG, PNG, or WebP.`);
                return;
            }

            if (file.size > MAX_SIZE_BYTES) {
                rejectSelection(`File "${file.name}" is too large (${(file.size / (1024 * 1024)).toFixed(1)} MB). Maximum size is 5 MB.`);
                return;
            }

        }

        selectedFiles.push(...files);
        updateFileInput();
        renderPreviews();
    }

    if (imageInput) {
        imageInput.addEventListener('change', function () {
            if (this.files && this.files.length > 0) {
                handleFiles(Array.from(this.files));
            }
        });
    }

    if (dropZone) {
        ['dragenter', 'dragover'].forEach(eventName => {
            dropZone.addEventListener(eventName, function (e) {
                e.preventDefault();
                e.stopPropagation();
                dropZone.classList.add('border-primary', 'bg-light');
            }, false);
        });

        ['dragleave', 'drop'].forEach(eventName => {
            dropZone.addEventListener(eventName, function (e) {
                e.preventDefault();
                e.stopPropagation();
                dropZone.classList.remove('border-primary', 'bg-light');
            }, false);
        });

        dropZone.addEventListener('drop', function (e) {
            const dt = e.dataTransfer;
            const files = dt.files;
            if (files && files.length > 0) {
                handleFiles(Array.from(files));
            }
        }, false);
    }

    // 4. Require at least one photo (existing or newly selected) before the form is submitted
    const mainForm = document.getElementById('listingMainForm');
    if (mainForm) {
        mainForm.addEventListener('submit', function (e) {
            const existingCount = previewContainer ? previewContainer.querySelectorAll('.preview-card-existing').length : 0;
            if (existingCount + selectedFiles.length < 1) {
                e.preventDefault();
                e.stopImmediatePropagation();
                showError('Please add at least one photo of your item before publishing.');
                if (dropZone) {
                    dropZone.classList.add('border-danger');
                    dropZone.scrollIntoView({ behavior: 'smooth', block: 'center' });
                }
            }
        }, true);
    }

    // Existing images removal handler (for Edit mode)
    document.querySelectorAll('.btn-remove-existing-image').forEach(btn => {
        btn.addEventListener('click', function () {
            const parentCard = this.closest('.preview-card-existing');
            if (parentCard) {
                parentCard.remove();
                renderPreviews();
            }
        });
    });
});
