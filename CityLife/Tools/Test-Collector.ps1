# PowerShell 7, отдельный процесс. Пишем только в каталог теста.
$ErrorActionPreference='Stop'
$root=Join-Path ([IO.Path]::GetTempPath()) ('CityLife-test-'+[guid]::NewGuid())
$base=Join-Path $PSScriptRoot '..\Diagnostics'
$files=@("$base\CollectionSchedule.cs","$base\CsvBatch.cs") + @(Get-ChildItem "$base\Storage" -Filter *.cs | ForEach-Object FullName)
$src=foreach($file in $files){(Get-Content -LiteralPath $file -Raw -Encoding UTF8) -replace '(?m)^using .+?;\r?$',''}
$code=@'
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.IO;
using CityLife.Diagnostics;
public static class Probe
{
    public static void Schedule()
    {
        int[] counts = new int[77];
        int[] districts = new int[128];
        int[] weekly = new int[128];
        for (uint frame = 0; frame < 4096; frame++)
        {
            int d = CollectionSchedule.District(frame);
            if (d >= 0) {
                districts[d]++;
                if (CollectionSchedule.Weekly(frame)) weekly[d]++;
            }
            foreach (int i in CollectionSchedule.Statistics[frame]) counts[i]++;
        }
        for (int d = 0; d < 128; d++)
            if (districts[d] != 16 || weekly[d] != 1) throw new Exception("District " + d);
        for (int i = 0; i < 77; i++)
            if (counts[i] != 16 && counts[i] != 1) throw new Exception("Statistic " + i);
        if (CollectionSchedule.Tick(23) != 1276 || CollectionSchedule.Tick(24) != 1329 ||
            CollectionSchedule.District(4095) != 127 || !CollectionSchedule.Weekly(4095))
            throw new Exception("Phase mismatch");
        if (SessionDirectory.Safe("CON") != "_CON" || SessionDirectory.Safe("../A:B").Contains("/"))
            throw new Exception("Bad city path");
    }

    public static string Overflow(string root)
    {
        var info = new SessionDirectory {City="Test",Instance="stress"};
        var worker = new BatchWriter(info,root);
        var b = new CsvBatch(0, DateTime.Now,"Periodic");
        b.Row("residents_sample","id",5);
        b.Row("population","district_id,population",0,12);
        b.Bytes=8500000;
        worker.Send(b);
        var large = new CsvBatch(256,DateTime.Now,"Periodic");
        large.Row("population","district_id,population",0,8);
        large.Bytes=9000000;
        worker.Send(large);
        if (!worker.Close() || worker.Failure()!=null) throw new Exception("overload");
        return info.Folder;
    }

    public static string Session(string root, string name, string id)
    {
        var info = new SessionDirectory {City=name, Instance=id, Map="test", Mode="LoadGame", GameBuild="test", GameStart="2025-01-01T00:00:00", LoadedAt="2026-01-01T00:00:00"};
        var worker = new BatchWriter(info,root);
        for (uint i=0;i<3;i++)
        {
            var b = new CsvBatch(1+256*i,new DateTime(2026,1,1).AddDays(i), i==0 ? "Initial":"Periodic");
            b.Row("population","district_id,population",0,10+i);
            b.Row("economy","cash_raw,delta_raw",100000,1000);
            b.Row("services","a,b,c,d,e,f,g,h,i",0,10,i==1?12:0,0,0,15,1,15,1);
            b.Row("text","value","Привет, \"город\"");
            worker.Send(b);
        }
        if(!worker.Close()) throw new Exception("Writer timeout");
        string error = worker.Failure();
        if(error!=null) throw new Exception(error);
        return info.Folder;
    }
}
'@
Add-Type -TypeDefinition ($code + [Environment]::NewLine + ($src -join [Environment]::NewLine))
[Probe]::Schedule()
$a=[Probe]::Session($root,'Берёзовск','city1')
$b=[Probe]::Session($root,'Новое имя','city1')
$c=[Probe]::Session($root,'Берёзовск','city2')
if((Split-Path $a) -ne (Split-Path $b) -or (Split-Path $c) -eq (Split-Path $a) -or (Split-Path $b -Leaf) -notlike '002 -*'){throw 'City identity'}
$runs=@(& "$PSScriptRoot\Read-Logs.ps1" -Root $root -All)
if($runs.Count -ne 3 -or ($runs | Where-Object { $_.Status -ne 'closed' -or $_.Change -ne 2 -or $_.Samples -ne 3 })){throw 'Summary'}
if(!(& "$PSScriptRoot\Read-Logs.ps1" -Session $b).Rollback){throw 'Missing rollback'}
if((Import-Csv -LiteralPath "$a\Diagnostics\text.csv")[0].value -ne 'Привет, "город"'){throw 'CSV escaping'}
if((Get-Content "$a\summary.md" -Raw) -notmatch 'Электричество'){throw 'Missing shortage'}
'PASS: 128 districts, 77 categories, CSV, city identity, rollback, summary and shutdown.'
$stress=[Probe]::Overflow($root)
$metadata=Get-Content -LiteralPath "$stress\session.json" -Raw | ConvertFrom-Json
if($metadata.dropped_batches -ne 1 -or $metadata.status -ne 'partial'){throw 'Missing queue pressure'}
if(@(Import-Csv "$stress\Diagnostics\gaps.csv").Count -ne 2){throw 'Missing gaps'}
if((Test-Path "$stress\Residents\residents_sample.csv") -or !(Test-Path "$stress\City\population.csv")){throw 'Bad priority'}
'PASS: pressure handling, lost rows and dropped batches.'
