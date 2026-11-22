// ==========================================================================
// SwapIt Front-end Interactions & Utilities (CSP Compliant)
// ==========================================================================

document.addEventListener('DOMContentLoaded', function () {

    // 1. Image Fallback Handling (Capturing Event - Replaces all inline onerror attributes)
    const placeholderUrl = '/images/placeholder.svg';
    document.addEventListener('error', function (e) {
        if (e.target && e.target.tagName && e.target.tagName.toLowerCase() === 'img') {
            if (!e.target.dataset.triedFallback) {
                e.target.dataset.triedFallback = 'true';
                e.target.src = placeholderUrl;
            }
        }
    }, true);

    // Initial check for images that failed before script loaded
    document.querySelectorAll('img').forEach(function (img) {
        if (img.complete && img.naturalHeight === 0) {
            img.src = placeholderUrl;
        }
    });

    // 2. Navigation History Back Actions (Replaces javascript:history.back() URLs)
    document.addEventListener('click', function (e) {
        const backBtn = e.target.closest('[data-action="history-back"]');
        if (backBtn) {
            e.preventDefault();
            window.history.back();
        }
    });

    // 3. Form Submit-Button Loading State
    document.querySelectorAll('form').forEach(function (form) {
        form.addEventListener('submit', function (e) {
            if (typeof $(form).valid === 'function' && !$(form).valid()) {
                return;
            }

            const submitBtn = form.querySelector('button[type="submit"]:not(.no-loading)');
            if (submitBtn && !submitBtn.disabled) {
                submitBtn.dataset.originalContent = submitBtn.innerHTML;
                const spinner = '<span class="spinner-border spinner-border-sm me-2" role="status" aria-hidden="true"></span>';
                submitBtn.innerHTML = spinner + (submitBtn.dataset.loadingText || 'Please wait...');
                submitBtn.classList.add('disabled');
            }
        });
    });

    // 4. Reusable Confirm Modal Wiring
    const confirmModalEl = document.getElementById('confirmModal');
    if (confirmModalEl) {
        confirmModalEl.addEventListener('show.bs.modal', function (event) {
            const button = event.relatedTarget;
            if (!button) return;

            const title = button.getAttribute('data-confirm-title') || 'Confirm Action';
            const message = button.getAttribute('data-confirm-message') || 'Are you sure you want to proceed?';
            const action = button.getAttribute('data-confirm-action') || '';
            const btnText = button.getAttribute('data-confirm-btn-text') || 'Confirm';
            const btnClass = button.getAttribute('data-confirm-btn-class') || 'btn-danger';

            const modalTitle = confirmModalEl.querySelector('.modal-title');
            const modalBody = confirmModalEl.querySelector('.modal-body-message');
            const modalForm = confirmModalEl.querySelector('#confirmModalForm');
            const confirmBtn = confirmModalEl.querySelector('#confirmModalSubmitBtn');

            if (modalTitle) modalTitle.textContent = title;
            if (modalBody) modalBody.textContent = message;
            if (modalForm && action) modalForm.setAttribute('action', action);
            if (confirmBtn) {
                confirmBtn.textContent = btnText;
                confirmBtn.className = 'btn ' + btnClass;
            }
        });
    }

    // 5. Listing Details Gallery Thumbnail Switcher
    const mainGalleryImage = document.getElementById('mainGalleryImage');
    const thumbnails = document.querySelectorAll('.thumb-item');
    if (mainGalleryImage && thumbnails.length > 0) {
        thumbnails.forEach(function (thumb) {
            thumb.addEventListener('click', function () {
                const targetSrc = this.getAttribute('data-full-src');
                if (targetSrc) {
                    mainGalleryImage.src = targetSrc;
                    thumbnails.forEach(t => t.classList.remove('active'));
                    this.classList.add('active');
                }
            });
        });
    }

    // 6. Avatar Upload File Preview
    const avatarInput = document.getElementById('avatarFileInput');
    const avatarPreview = document.getElementById('avatarPreviewImage');
    if (avatarInput && avatarPreview) {
        avatarInput.addEventListener('change', function () {
            const file = this.files[0];
            if (file) {
                const reader = new FileReader();
                reader.onload = function (e) {
                    avatarPreview.src = e.target.result;
                };
                reader.readAsDataURL(file);
            }
        });
    }

    // 7. Interactive Star Rating Widget (Reviews/Create)
    const starWidget = document.getElementById('starRatingWidget');
    const ratingInput = document.getElementById('ratingInput');
    const ratingLabel = document.getElementById('ratingLabel');
    if (starWidget && ratingInput) {
        const starButtons = starWidget.querySelectorAll('.star-btn');
        const labels = {
            1: '1 - Terrible',
            2: '2 - Poor',
            3: '3 - Average',
            4: '4 - Very Good',
            5: '5 - Excellent'
        };

        function updateStars(val) {
            starButtons.forEach(function (btn) {
                const btnVal = parseInt(btn.getAttribute('data-value'), 10);
                const icon = btn.querySelector('i');
                if (icon) {
                    if (btnVal <= val) {
                        icon.classList.remove('bi-star');
                        icon.classList.add('bi-star-fill');
                    } else {
                        icon.classList.remove('bi-star-fill');
                        icon.classList.add('bi-star');
                    }
                }
            });
            if (ratingLabel && labels[val]) {
                ratingLabel.textContent = labels[val];
            }
        }

        starButtons.forEach(function (btn) {
            btn.addEventListener('click', function () {
                const val = parseInt(this.getAttribute('data-value'), 10);
                ratingInput.value = val;
                updateStars(val);
            });
        });

        // Initialize display
        const initVal = parseInt(ratingInput.value, 10) || 5;
        updateStars(initVal);
    }

    // 8. Textarea Character Counters
    function setupCharCounter(textareaId, counterId, maxLen) {
        const textarea = document.getElementById(textareaId);
        const counter = document.getElementById(counterId);
        if (textarea && counter) {
            const updateCount = function () {
                counter.textContent = textarea.value.length + '/' + maxLen;
            };
            textarea.addEventListener('input', updateCount);
            updateCount();
        }
    }

    setupCharCounter('Description', 'reportCharCounter', 1000);
    setupCharCounter('Comment', 'reviewCharCounter', 1000);
    setupCharCounter('Message', 'charCounter', 500);

    // 9. Swap Proposal Selectable Item Cards (Swaps/Propose)
    const proposalRadios = document.querySelectorAll('.item-radio');
    if (proposalRadios.length > 0) {
        proposalRadios.forEach(function (radio) {
            radio.addEventListener('change', function () {
                document.querySelectorAll('.selectable-card').forEach(function (card) {
                    card.classList.remove('border-teal', 'shadow-xs', 'bg-teal-subtle');
                    card.classList.add('border');
                });
                if (this.checked) {
                    const parentCard = this.closest('.selectable-card');
                    if (parentCard) {
                        parentCard.classList.remove('border');
                        parentCard.classList.add('border-teal', 'shadow-xs', 'bg-teal-subtle');
                    }
                }
            });
        });
    }

    // 10. Swap Confirmation Address Radio Cards (SwapOrders/Confirm)
    const addressRadios = document.querySelectorAll('.address-radio');
    if (addressRadios.length > 0) {
        addressRadios.forEach(function (radio) {
            radio.addEventListener('change', function () {
                document.querySelectorAll('.address-card').forEach(function (card) {
                    card.classList.remove('border-teal', 'bg-teal-subtle', 'shadow-xs');
                });
                if (this.checked) {
                    const parentCard = this.closest('.address-card');
                    if (parentCard) {
                        parentCard.classList.add('border-teal', 'bg-teal-subtle', 'shadow-xs');
                    }
                }
            });
        });
    }
});
