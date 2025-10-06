using RhythmBase;
using RhythmBase.RhythmDoctor.Components;
using System.IO.Compression;

BadApple badApple = new() {
	FrameCount = 6514,//6514,
	Size = 4000,
	Depth = 7,
};
RDLevel level = badApple.Run();
string filepath = @"E:\30698\Videos\badapplelevel\main.rdlevel";
level.SaveToFile(filepath);
string sourceDirectoryName = @"E:\30698\Videos\badapplelevel";
string destinationArchiveFileName = @"E:\30698\Videos\level.rdzip";
File.Delete(destinationArchiveFileName);
ZipFile.CreateFromDirectory(sourceDirectoryName, destinationArchiveFileName);