using System;
using System.IO;
using System.Linq;
using UnityEngine;
using Tide;

public static class Checklist
{
    public static void Run()
    {
        var dir=Environment.GetEnvironmentVariable("TIDE_EVIDENCE");
        Directory.CreateDirectory(".audit");
        int failures=0;
        foreach(string suite in Environment.GetEnvironmentVariable("TIDE_SUITES").Split(' '))
        {
            var path=Path.Combine(dir,suite+".tsv");
            try { Test.Invoke(suite,path); }
            catch (Exception error) { File.AppendAllText(path, "ERROR\t"+suite+"\t"+error.GetBaseException()+"\n"); }
            var rows=File.ReadAllLines(path);
            int failed=rows.Count(r=>r.StartsWith("ERROR\t") || r.StartsWith("FAIL\t") || r.StartsWith("MISSING\t"));
            if(rows.Length==0 || failed>0) failures++;
            Debug.Log($"TIDE feature {suite} results={rows.Length} failures={failed}");
        }
        if (failures!=0) throw new Exception(failures+" suites failed");
        Debug.Log("TIDE OK Checklist");
    }
}
