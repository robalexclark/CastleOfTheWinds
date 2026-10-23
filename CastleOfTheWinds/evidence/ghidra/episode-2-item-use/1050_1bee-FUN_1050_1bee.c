// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1050:1bee; signature and types are provisional.
// Calls: [FUN_1050_196c, FUN_1010_0932]
// Callers: [FUN_10c8_0df2, FUN_1050_1b92]

void __stdcall16far FUN_1050_1bee(int *param_1)

{
  byte bVar1;
  int iVar2;
  int iVar3;
  byte *pbVar4;
  undefined2 uVar5;
  uint uVar6;
  int iVar7;
  int iVar8;
  uint uVar9;
  byte bStack_9;
  byte local_6;
  
  iVar2 = *param_1;
  uVar9 = iVar2 + 0x28;
  iVar3 = *(int *)(iVar2 + 0x24);
  if ((*(byte *)(iVar2 + 9) & 0x40) == 0) {
    for (; uVar9 < iVar3 * 5 + iVar2 + 0x28U; uVar9 = uVar9 + 5) {
      iVar8 = *(int *)*(undefined2 *)(uVar9 + 3);
      uVar6 = iVar2 + 0x28;
      pbVar4 = (byte *)*(int *)*(undefined2 *)(uVar9 + 3);
      bVar1 = *pbVar4;
      if (((pbVar4[9] & 1) == 0) && (iVar7 = FUN_1050_196c(0,iVar8), iVar7 == 0)) {
        bStack_9 = 0xfa;
      }
      else {
        bStack_9 = *(byte *)(iVar8 + 1);
      }
      while ((uVar6 < uVar9 &&
             (pbVar4 = (byte *)*(undefined2 *)*(undefined2 *)(uVar6 + 3),
             *(byte *)*(undefined2 *)*(undefined2 *)(uVar6 + 3) <= bVar1))) {
        if (bVar1 == *pbVar4) {
          if (((pbVar4[9] & 1) == 0) && (iVar8 = FUN_1050_196c(0,pbVar4), iVar8 == 0)) {
            local_6 = 0xfa;
          }
          else {
            local_6 = pbVar4[1];
          }
          if (bStack_9 < local_6) break;
        }
        uVar6 = uVar6 + 5;
      }
      if (uVar6 < uVar9) {
        uVar5 = *(undefined2 *)(uVar9 + 3);
        FUN_1010_0932(uVar6 + 5,uVar6,((int)(uVar9 - uVar6) / 5) * 5);
        *(undefined2 *)(uVar6 + 3) = uVar5;
      }
    }
  }
  return;
}


