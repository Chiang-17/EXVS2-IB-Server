// 触发浏览器下载（用于「导出到本地」按钮）
window.downloadFile = function (url) {
    var link = document.createElement('a');
    link.href = url;
    link.download = '';
    link.style.display = 'none';
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
};
