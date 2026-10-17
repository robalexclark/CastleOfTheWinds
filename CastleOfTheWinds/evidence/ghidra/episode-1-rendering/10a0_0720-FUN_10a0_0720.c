// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a0:0720; signature and types are provisional.
// Calls: [FUN_10a0_13de, FUN_10a0_081a, FUN_10a0_0868]
// Callers: [FUN_10a0_03aa]

void __stdcall16far
FUN_10a0_0720(int param_1,int param_2,int param_3,int param_4,undefined2 param_5)

{
  byte *pbVar1;
  byte *pbVar2;
  byte *pbVar3;
  int iVar4;
  int iVar5;
  byte *pbVar6;
  int iVar7;
  
  iVar5 = (param_4 - DAT_10f8_4be8) * 0x20;
  pbVar3 = (byte *)((param_4 * 0x40 + param_3) * 3 + 0xce2);
  do {
    iVar7 = param_3;
    if (param_2 <= iVar7) {
      return;
    }
    for (; (iVar7 < param_2 && ((0xf < *pbVar3 || (pbVar3[2] != 0)))); pbVar3 = pbVar3 + 3) {
      FUN_10a0_0868(-(param_1 != 0) & 4,param_5,pbVar3);
      iVar7 = iVar7 + 1;
    }
    if (param_2 <= iVar7) {
      return;
    }
    pbVar2 = pbVar3;
    pbVar6 = pbVar3;
    param_3 = iVar7;
    do {
      pbVar3 = pbVar6 + 3;
      param_3 = param_3 + 1;
      if ((param_2 <= param_3) || ((uint)*pbVar3 != (uint)*pbVar2)) break;
      pbVar1 = pbVar6 + 5;
      pbVar6 = pbVar3;
    } while (*pbVar1 == 0);
    if (param_3 != iVar7) {
      iVar4 = (uint)*pbVar2 * 4;
      FUN_10a0_13de(*(byte *)(iVar4 + 0x10d) & 0x7f,param_5);
      FUN_10a0_081a(*(undefined2 *)((*(byte *)(iVar4 + 0x10d) & 0x7f) * 2 + 0x3cfe),param_3,iVar7,
                    iVar5 + 0x20,iVar5,param_5);
    }
  } while( true );
}


