
$(document).ready(function () {
	$('#cmsdialogclose').click(function () { document.getElementById('cmsdialog').close(); });
});

function SetupEvents() {
	console.log('setup events');
	$('#content').click(function () { LetsEdit(); });
	$('#ce_pagetitle').click(function () { LetsEdit(); });
}

function LetsEdit() {
	console.log('let edit');
	$('#content').trumbowyg();
	$('.buttonright.hide').show();
}

//document.getElementById('cmsdialogclose').addEventListener('click', function () {
//	document.getElementById('cmsdialog').close();
//});


// ----- Image picker -----------------------------------------------------------------
// The editors' "Insert image" button (the cmsimage plugin below) opens #imagepicker.
// Picking a thumbnail and pressing Insert (or double-clicking it) puts
// <img class="cms-img" src="/uploads/..._w.jpg" alt="..."> where the cursor was.
(function () {
	var editor = null;      // the Trumbowyg editor waiting for an image
	var currentDir = '';    // last folder shown, so the picker reopens where it was
	var selected = null;    // the chosen .pickerimage button

	function byId(id) { return document.getElementById(id); }

	function select(button) {
		if (selected) selected.classList.remove('selected');
		selected = button;
		if (selected) selected.classList.add('selected');
		byId('imagepickerinsert').disabled = !selected;
	}

	function load(dir) {
		select(null);
		return fetch('/admin/getimagepicker?dir=' + encodeURIComponent(dir), { headers: { 'HX-Request': 'true' } })
			.then(function (r) { return r.text(); })
			.then(function (html) {
				byId('imagepickerbody').innerHTML = html;
				var shown = byId('imagepickerdir');
				currentDir = shown ? shown.dataset.dir : '';
			});
	}

	function insert() {
		if (!selected || !editor) return;
		var img = document.createElement('img');
		img.setAttribute('src', selected.dataset.src); // keep it relative, not the absolute URL
		img.alt = byId('imagepickeralt').value.trim();
		img.className = 'cms-img';
		// close first: while the modal picker is open the editor behind it is inert and can't take the insert
		byId('imagepicker').close();
		editor.restoreRange();
		editor.execCmd('insertHTML', img.outerHTML, false, true);
		editor.syncCode();
	}

	window.openImagePicker = function (trumbowyg) {
		editor = trumbowyg;
		trumbowyg.saveRange();
		byId('imagepickeralt').value = '';
		load(currentDir).catch(function () { return load(''); });
		byId('imagepicker').showModal();
	};

	document.addEventListener('click', function (e) {
		if (!e.target.closest) return;
		if (e.target.closest('#imagepickerclose')) { byId('imagepicker').close(); return; }
		if (e.target.closest('#imagepickerinsert')) { insert(); return; }
		var folder = e.target.closest('#imagepickerbody [data-dir]');
		if (folder) { load(folder.dataset.dir); return; }
		var image = e.target.closest('#imagepickerbody .pickerimage');
		if (image) select(image);
	});

	document.addEventListener('dblclick', function (e) {
		var image = e.target.closest && e.target.closest('#imagepickerbody .pickerimage');
		if (image) { select(image); insert(); }
	});

	document.addEventListener('change', function (e) {
		if (e.target.id !== 'imagepickerfiles' || e.target.files.length === 0) return;
		var data = new FormData();
		Array.prototype.forEach.call(e.target.files, function (f) { data.append('uploadfiles', f); });
		data.append('targetDirectory', currentDir);
		byId('imagepickerprogress').hidden = false;
		fetch('/admin/upload', { method: 'POST', body: data, headers: { 'HX-Request': 'true' } })
			.then(function () { return load(currentDir); })
			.finally(function () {
				byId('imagepickerprogress').hidden = true;
				e.target.value = '';
			});
	});
})();

// The "Insert image" button for every editor. Editors with default buttons get it in
// place of Trumbowyg's insertImage (which only asks for a URL); editors with their own
// button list add 'cmsimage' to it.
$.extend(true, $.trumbowyg, {
	plugins: {
		cmsimage: {
			init: function (trumbowyg) {
				trumbowyg.addBtnDef('cmsimage', {
					fn: function () { openImagePicker(trumbowyg); },
					ico: 'insertImage',
					title: 'Insert image'
				});
			}
		}
	}
});
$.trumbowyg.defaultOptions.btns.forEach(function (group) {
	var i = group.indexOf('insertImage');
	if (i >= 0) group[i] = 'cmsimage';
});
